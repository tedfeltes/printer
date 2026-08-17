/*
 * printhead.h — L1 driver API for the field printer.
 *
 * Two implementations live behind this header:
 *   - printhead_ftp628.c   (clean-sheet variant, 58 mm thermal line head)
 *   - printhead_hr200rc.c  (retrofit variant, Casio HR-200RC drum + hammer)
 *
 * The rasterizer / scheduler (L2) sees only this header. Swapping the
 * print engine at build time is a matter of picking the .c file.
 *
 * See docs/07-firmware.md for context.
 */
#ifndef PRINTHEAD_H
#define PRINTHEAD_H

#include <stdint.h>
#include <stddef.h>

#ifdef __cplusplus
extern "C" {
#endif

/* Opaque driver context. Definition lives in the .c file. */
struct printhead_ctx_s;
typedef struct printhead_ctx_s printhead_ctx_t;

typedef enum {
    PRINTHEAD_OK              = 0,
    PRINTHEAD_ERR_HW          = -1, /* SPI/GPIO/ADC failure */
    PRINTHEAD_ERR_PAPER_OUT   = -2, /* photointerrupter says no paper */
    PRINTHEAD_ERR_OVERHEAT    = -3, /* head thermistor above safe limit */
    PRINTHEAD_ERR_NOT_READY   = -4, /* printhead_init() not called */
    PRINTHEAD_ERR_BAD_ARG     = -5,
    PRINTHEAD_ERR_UNSUPPORTED = -6, /* e.g. cut on a headless mechanism */
} printhead_result_t;

/**
 * Bring up the head. Blocks until the driver is ready to accept rows.
 * Returns PRINTHEAD_OK, or a negative error.
 */
printhead_result_t printhead_init(printhead_ctx_t *ctx);

/**
 * Print one row of `len` bytes (bit-packed, MSB = leftmost dot).
 * For the reference 58 mm heads len must equal 48 (384 dots / 8).
 * For the impact variant this is a no-op: use printhead_text_line().
 */
printhead_result_t printhead_row(printhead_ctx_t *ctx,
                                 const uint8_t *row, size_t len);

/**
 * Print one line of text through the impact drum + hammer engine.
 * `text` is ASCII, restricted to the drum glyph set; anything else is
 * substituted with `?`. Length is clamped to the drum's column count
 * (24 on the HR-200RC). For the thermal variant this is unsupported.
 */
printhead_result_t printhead_text_line(printhead_ctx_t *ctx,
                                       const char *text);

/**
 * Advance paper by `microsteps` motor microsteps.
 * The physical mm/microstep depends on the driver; the reference
 * clean-sheet driver uses 0.125 mm/microstep so `microsteps = 8`
 * feeds 1 mm.
 */
printhead_result_t printhead_feed(printhead_ctx_t *ctx, uint32_t microsteps);

/**
 * Read the on-head thermistor. Returns temperature in tenths of a °C
 * (e.g. 235 = 23.5 °C). Used by the L2 scheduler to derate strobe
 * energy in the thermal-history model.
 */
printhead_result_t printhead_thermistor_c10(printhead_ctx_t *ctx,
                                            int16_t *out_c10);

/**
 * Cut paper if a cutter is fitted (variant B, FTP-628MCL103).
 * Falls through to PRINTHEAD_ERR_UNSUPPORTED on headless mechanisms.
 */
printhead_result_t printhead_cut(printhead_ctx_t *ctx);

/**
 * Power the head down between jobs to save current. Any subsequent
 * printhead_row / printhead_text_line automatically re-powers.
 */
void printhead_suspend(printhead_ctx_t *ctx);

/** Capabilities bitmask returned by printhead_caps(). */
enum {
    PRINTHEAD_CAP_BITMAP = 1u << 0, /* supports printhead_row */
    PRINTHEAD_CAP_TEXT   = 1u << 1, /* supports printhead_text_line */
    PRINTHEAD_CAP_CUT    = 1u << 2, /* supports printhead_cut */
    PRINTHEAD_CAP_2COLOR = 1u << 3, /* has black + red 2-color paper */
};

uint32_t printhead_caps(printhead_ctx_t *ctx);

#ifdef __cplusplus
}
#endif
#endif /* PRINTHEAD_H */
