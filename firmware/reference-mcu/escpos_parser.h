/*
 * escpos_parser.h — minimal ESC/POS byte-stream parser.
 *
 * Supported subset (see docs/07-firmware.md for the full list):
 *   ESC @   ESC J n   ESC d n   ESC ! n   ESC t n
 *   GS V m  GS v 0 m xL xH yL yH d1..dN   GS ( X ...
 *   LF CR HT
 *
 * The parser is call-back based so the same parser drives either
 * print engine: raster bitmaps go to `on_raster`, plain text to
 * `on_text`, paper motion to `on_feed`, and the `GS ( X` custom
 * extensions (STAKE_TAG, STRIP_PLOT_HEADER, CANCEL) to `on_custom`.
 *
 * State is embedded in escpos_parser_t so multiple streams (BLE,
 * USB-CDC) can be parsed in parallel with independent contexts.
 */
#ifndef ESCPOS_PARSER_H
#define ESCPOS_PARSER_H

#include <stdint.h>
#include <stddef.h>

#ifdef __cplusplus
extern "C" {
#endif

typedef struct escpos_cb_s escpos_cb_t;

struct escpos_cb_s {
    void (*on_text)(void *user, const uint8_t *p, size_t n);
    void (*on_feed)(void *user, uint16_t dots);
    void (*on_lines)(void *user, uint8_t lines);
    void (*on_cut)(void *user, uint8_t mode);
    void (*on_raster)(void *user, uint16_t w_bytes, uint16_t h_rows,
                      const uint8_t *pixels, size_t n_bytes);
    void (*on_attribute)(void *user, uint8_t mask);
    void (*on_charset)(void *user, uint8_t table);
    void (*on_custom)(void *user, uint8_t opcode,
                      const uint8_t *payload, size_t n);
};

typedef struct {
    const escpos_cb_t *cb;
    void *user;
    enum {
        ES_TOP,
        ES_ESC,       /* saw ESC, expecting next opcode */
        ES_GS,        /* saw GS,  expecting next opcode */
        ES_ARG1,      /* one-byte argument */
        ES_RASTER_HDR,/* GS v 0 m + 4 size bytes */
        ES_RASTER_DATA,
        ES_CUSTOM_HDR,/* GS ( X pL pH opcode */
        ES_CUSTOM_DATA,
    } state;
    uint8_t opcode;   /* current command being parsed */
    uint8_t sub;      /* subcommand / argument slot */
    uint16_t raster_w;
    uint16_t raster_h;
    uint32_t bytes_expected;
    uint32_t bytes_seen;
    uint8_t  buf[8];
    uint8_t  buf_len;
} escpos_parser_t;

void escpos_parser_init(escpos_parser_t *p,
                        const escpos_cb_t *cb,
                        void *user);

/** Feed a chunk of bytes into the parser. Safe to call in the ISR path
 *  for small chunks; the callbacks are invoked synchronously. */
void escpos_parser_push(escpos_parser_t *p, const uint8_t *bytes, size_t n);

#ifdef __cplusplus
}
#endif
#endif /* ESCPOS_PARSER_H */
