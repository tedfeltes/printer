/*
 * escpos_parser.c — see escpos_parser.h.
 *
 * The parser is deliberately small and non-buffering: raster data is
 * streamed straight through the on_raster callback in chunks, and the
 * callback is responsible for handing those chunks to the print head
 * one row at a time. Custom-opcode payloads use a small on-stack
 * buffer (16 bytes) that fits the STAKE_TAG and STRIP_PLOT_HEADER
 * payloads used in the reference application (see docs/07-firmware.md).
 */

#include "escpos_parser.h"
#include <string.h>

#define BYTE_ESC 0x1B
#define BYTE_GS  0x1D
#define BYTE_LF  0x0A
#define BYTE_CR  0x0D
#define BYTE_HT  0x09

static void reset_to_top(escpos_parser_t *p)
{
    p->state = ES_TOP;
    p->opcode = 0;
    p->sub = 0;
    p->buf_len = 0;
    p->bytes_expected = 0;
    p->bytes_seen = 0;
}

void escpos_parser_init(escpos_parser_t *p,
                        const escpos_cb_t *cb, void *user)
{
    memset(p, 0, sizeof(*p));
    p->cb = cb;
    p->user = user;
    p->state = ES_TOP;
}

static inline void emit_text(escpos_parser_t *p, const uint8_t *bytes, size_t n)
{
    if (n && p->cb && p->cb->on_text) p->cb->on_text(p->user, bytes, n);
}

void escpos_parser_push(escpos_parser_t *p, const uint8_t *bytes, size_t n)
{
    size_t i = 0;
    while (i < n) {
        uint8_t b = bytes[i];

        switch (p->state) {

        case ES_TOP: {
            /* Fast path: run of literal text bytes until an ESC/GS/LF/CR. */
            size_t run_start = i;
            while (i < n) {
                b = bytes[i];
                if (b == BYTE_ESC || b == BYTE_GS ||
                    b == BYTE_LF  || b == BYTE_CR)
                    break;
                i++;
            }
            if (i > run_start) emit_text(p, &bytes[run_start], i - run_start);
            if (i == n) return;
            b = bytes[i];
            if (b == BYTE_ESC) { p->state = ES_ESC; i++; break; }
            if (b == BYTE_GS)  { p->state = ES_GS;  i++; break; }
            emit_text(p, &b, 1); i++; break;
        }

        case ES_ESC:
            p->opcode = b; i++;
            switch (b) {
            case '@': /* init */
                reset_to_top(p); break;
            case 'J': case 'd': case '!': case 't':
                p->state = ES_ARG1; break;
            default:
                /* Unknown ESC command: swallow and return to top. */
                reset_to_top(p); break;
            }
            break;

        case ES_ARG1: {
            uint8_t arg = b; i++;
            switch (p->opcode) {
            case 'J': if (p->cb && p->cb->on_feed)      p->cb->on_feed(p->user, arg); break;
            case 'd': if (p->cb && p->cb->on_lines)     p->cb->on_lines(p->user, arg); break;
            case '!': if (p->cb && p->cb->on_attribute) p->cb->on_attribute(p->user, arg); break;
            case 't': if (p->cb && p->cb->on_charset)   p->cb->on_charset(p->user, arg); break;
            }
            reset_to_top(p);
            break;
        }

        case ES_GS:
            p->opcode = b; i++;
            switch (b) {
            case 'V': p->state = ES_ARG1; break;
            case 'v': p->sub = 0; p->buf_len = 0; p->state = ES_RASTER_HDR; break;
            case '(': p->sub = 0; p->buf_len = 0; p->state = ES_CUSTOM_HDR; break;
            default:  reset_to_top(p); break;
            }
            break;

        case ES_RASTER_HDR: {
            /* Expect: 0x30 (m=0) xL xH yL yH. Older firmwares emit the
             * m byte, some skip it; we accept both. */
            p->buf[p->buf_len++] = b; i++;
            if (p->buf_len == 5) {
                /* 'GS v 0' followed by xL xH yL yH */
                if (p->buf[0] != 0x30) { reset_to_top(p); break; }
                p->raster_w = (uint16_t)p->buf[1] | ((uint16_t)p->buf[2] << 8);
                p->raster_h = (uint16_t)p->buf[3] | ((uint16_t)p->buf[4] << 8);
                p->bytes_expected = (uint32_t)p->raster_w * (uint32_t)p->raster_h;
                p->bytes_seen = 0;
                p->state = ES_RASTER_DATA;
            }
            break;
        }

        case ES_RASTER_DATA: {
            uint32_t remaining = p->bytes_expected - p->bytes_seen;
            uint32_t take = (uint32_t)(n - i);
            if (take > remaining) take = remaining;
            if (p->cb && p->cb->on_raster && take)
                p->cb->on_raster(p->user, p->raster_w, p->raster_h,
                                 &bytes[i], (size_t)take);
            p->bytes_seen += take;
            i += take;
            if (p->bytes_seen >= p->bytes_expected) reset_to_top(p);
            break;
        }

        case ES_CUSTOM_HDR:
            /* GS ( X pL pH opcode payload... */
            p->buf[p->buf_len++] = b; i++;
            if (p->buf_len == 4) {
                if (p->buf[0] != 'X') { reset_to_top(p); break; }
                uint16_t payload_len = (uint16_t)p->buf[1] |
                                       ((uint16_t)p->buf[2] << 8);
                if (payload_len == 0) payload_len = 1; /* opcode itself */
                p->opcode = p->buf[3];
                p->bytes_expected = payload_len - 1; /* opcode already consumed */
                p->bytes_seen = 0;
                p->buf_len = 0;
                p->state = ES_CUSTOM_DATA;
            }
            break;

        case ES_CUSTOM_DATA: {
            uint32_t remaining = p->bytes_expected - p->bytes_seen;
            uint32_t take = (uint32_t)(n - i);
            if (take > remaining) take = remaining;
            /* Copy up to 16 bytes into buf then dispatch. Anything
             * larger is unlikely for our custom opcodes; truncate. */
            for (uint32_t k = 0; k < take && p->buf_len < sizeof(p->buf); k++)
                p->buf[p->buf_len++] = bytes[i + k];
            p->bytes_seen += take;
            i += take;
            if (p->bytes_seen >= p->bytes_expected) {
                if (p->cb && p->cb->on_custom)
                    p->cb->on_custom(p->user, p->opcode, p->buf, p->buf_len);
                reset_to_top(p);
            }
            break;
        }
        }
    }
}
