/*
 * printhead_hr200rc.c — L1 driver skeleton for the Casio HR-200RC
 * drum + hammer print engine (retrofit variant A; see
 * docs/05-retrofit-hr200rc.md).
 *
 * The HR-200RC has a rotating type drum whose position is indexed by
 * an optical home sensor, plus a single hammer that fires against a
 * character position on the drum via an inked ribbon path (Casio
 * IR-40 ink roller). Paper is stepped by a small stepper motor
 * behind the platen. All signals are exposed on the ribbon connector
 * mapped in docs/05.
 *
 * This driver is *text-only*. The rasterizer (L2) never calls
 * printhead_row() on this engine.
 */

#include "printhead.h"
#include <string.h>

/* ------------------------------------------------------------------ */
/* Engine constants                                                    */
/* ------------------------------------------------------------------ */

#define HR200_COLUMNS         24 /* text columns per row */
#define HR200_DRUM_POSITIONS  40 /* placeholder; TODO verify via scope */
#define HR200_STEP_US        250 /* drum step pulse width */
#define HR200_HAMMER_US     1500 /* hammer strike pulse width */
#define HR200_HAMMER_COOL_US 2000

/* Drum home takes at most one full revolution: */
#define HR200_HOME_TIMEOUT_MS 200

/* Drum glyph set (must match the physical drum ordering). This is a
 * PLACEHOLDER — verify against the actual mechanism. See
 * docs/05-retrofit-hr200rc.md for the reverse-engineering task. */
static const char HR200_DRUM_GLYPHS[HR200_DRUM_POSITIONS] =
    "0123456789ABCDEFGHIJKLMNOPQRSTUV +-*/.,";

/* ------------------------------------------------------------------ */
/* Context                                                             */
/* ------------------------------------------------------------------ */

struct printhead_ctx_s {
    uint8_t  ready;
    uint16_t drum_position;
    uint32_t lines_printed;
};
static struct printhead_ctx_s g_ctx;

printhead_ctx_t *printhead_default(void) { return &g_ctx; }

/* ------------------------------------------------------------------ */
/* HAL glue                                                            */
/* ------------------------------------------------------------------ */

static inline void gpio_drum_step(void)          { /* pulse DRUM_STEP */ }
static inline int  gpio_drum_home_asserted(void) { return 0; }
static inline void gpio_hammer_strike(void)      { /* pulse HAMMER_STROBE */ }
static inline void stepper_paper_step(uint32_t microsteps) { (void)microsteps; }
static inline int  gpio_paper_out_asserted(void) { return 0; }

/* ------------------------------------------------------------------ */
/* Helpers                                                             */
/* ------------------------------------------------------------------ */

static inline void udelay(uint32_t us) { (void)us; /* replace with k_busy_wait */ }

static int drum_home(printhead_ctx_t *ctx)
{
    uint32_t steps = 0;
    while (!gpio_drum_home_asserted()) {
        gpio_drum_step();
        udelay(HR200_STEP_US);
        if (++steps > (uint32_t)(HR200_DRUM_POSITIONS * 2))
            return -1;
    }
    ctx->drum_position = 0;
    return 0;
}

static int drum_seek_to_glyph(printhead_ctx_t *ctx, char c)
{
    /* Sanitize: unknown glyphs become '?', which we then map to space
     * because HR200_DRUM_GLYPHS may not contain '?'. */
    if (c == 0) return -1;
    if (c >= 'a' && c <= 'z') c = (char)(c - 'a' + 'A');

    int target = -1;
    for (int i = 0; i < HR200_DRUM_POSITIONS; i++)
        if (HR200_DRUM_GLYPHS[i] == c) { target = i; break; }
    if (target < 0) {
        /* Fall through to space if the drum has one. */
        for (int i = 0; i < HR200_DRUM_POSITIONS; i++)
            if (HR200_DRUM_GLYPHS[i] == ' ') { target = i; break; }
        if (target < 0) return -1;
    }

    while (ctx->drum_position != (uint16_t)target) {
        gpio_drum_step();
        udelay(HR200_STEP_US);
        ctx->drum_position = (ctx->drum_position + 1) % HR200_DRUM_POSITIONS;
    }
    return 0;
}

/* ------------------------------------------------------------------ */
/* L1 API                                                              */
/* ------------------------------------------------------------------ */

printhead_result_t printhead_init(printhead_ctx_t *ctx)
{
    if (!ctx) return PRINTHEAD_ERR_BAD_ARG;
    memset(ctx, 0, sizeof(*ctx));
    ctx->ready = 1;
    if (drum_home(ctx) != 0) return PRINTHEAD_ERR_HW;
    return PRINTHEAD_OK;
}

printhead_result_t printhead_row(printhead_ctx_t *ctx,
                                 const uint8_t *row, size_t len)
{
    (void)ctx; (void)row; (void)len;
    return PRINTHEAD_ERR_UNSUPPORTED;
}

printhead_result_t printhead_text_line(printhead_ctx_t *ctx, const char *text)
{
    if (!ctx || !ctx->ready)      return PRINTHEAD_ERR_NOT_READY;
    if (!text)                    return PRINTHEAD_ERR_BAD_ARG;
    if (gpio_paper_out_asserted()) return PRINTHEAD_ERR_PAPER_OUT;

    /* One column at a time: seek drum → fire hammer → next column.
     * Casio's original firmware does the same thing (see the HR-200RC
     * service manual's "print cycle" timing diagram). */
    for (uint8_t col = 0; col < HR200_COLUMNS; col++) {
        char c = text[col];
        if (c == 0) break;
        if (drum_seek_to_glyph(ctx, c) != 0) return PRINTHEAD_ERR_HW;
        gpio_hammer_strike();
        udelay(HR200_HAMMER_US);
        udelay(HR200_HAMMER_COOL_US);
        /* Column advance is handled by the drum in the HR-200RC
         * mechanism; no per-column paper step needed. */
    }
    stepper_paper_step(48); /* one line feed; verify microstep count */
    ctx->lines_printed++;
    return PRINTHEAD_OK;
}

printhead_result_t printhead_feed(printhead_ctx_t *ctx, uint32_t microsteps)
{
    if (!ctx || !ctx->ready) return PRINTHEAD_ERR_NOT_READY;
    stepper_paper_step(microsteps);
    return PRINTHEAD_OK;
}

printhead_result_t printhead_thermistor_c10(printhead_ctx_t *ctx,
                                            int16_t *out_c10)
{
    /* No thermistor on the HR-200RC engine. Return ambient placeholder. */
    if (!ctx || !ctx->ready || !out_c10) return PRINTHEAD_ERR_BAD_ARG;
    *out_c10 = 250;
    return PRINTHEAD_OK;
}

printhead_result_t printhead_cut(printhead_ctx_t *ctx)
{
    (void)ctx;
    return PRINTHEAD_ERR_UNSUPPORTED; /* no cutter fitted */
}

void printhead_suspend(printhead_ctx_t *ctx)
{
    (void)ctx; /* engine has no head-power rail to gate */
}

uint32_t printhead_caps(printhead_ctx_t *ctx)
{
    (void)ctx;
    return PRINTHEAD_CAP_TEXT;
}
