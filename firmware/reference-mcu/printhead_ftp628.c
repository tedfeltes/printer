/*
 * printhead_ftp628.c — L1 driver skeleton for the Fujitsu FTP-628MCL
 * family of 58 mm thermal line print mechanisms (also compatible with
 * SII LTPA245 and APS ELM205 with a change of pinmap).
 *
 * Target: Nordic nRF52840 + Zephyr, but the ifdefs let this compile on
 * any MCU that provides an equivalent SPI + GPIO + ADC HAL.
 *
 * Datasheet references (must be cross-checked against the exact head
 * you buy — the numbers below are a *starting point*):
 *   - Fujitsu FTP-628MCL101 / -103 application note (2019 rev)
 *   - Common industry values for 384-dot, 8 dots/mm heads, 24 V/7.4 V
 *     variants
 *
 * See docs/06-cleansheet-thermal.md and docs/07-firmware.md.
 */

#include "printhead.h"

/*
 * NOTE: this file compiles under -DPRINTHEAD_STUB to expose the API
 * shape without pulling in a Zephyr project. Real bring-up replaces
 * the stub bodies with Zephyr driver calls.
 */

#include <string.h>

/* ------------------------------------------------------------------ */
/* Head timing constants (TUNE per datasheet)                          */
/* ------------------------------------------------------------------ */

/* TODO(printhead-tune): confirm against Fujitsu FTP-628MCL app note */
#define FTP628_DOTS          384
#define FTP628_ROW_BYTES     ((FTP628_DOTS + 7) / 8)
#define FTP628_STROBE_GROUPS 7
#define FTP628_DOTS_PER_GROUP (FTP628_DOTS / FTP628_STROBE_GROUPS + 1)

/* Base strobe on-time at 25 °C and 7.4 V head rail, black dot count
 * = FTP628_DOTS_PER_GROUP. Actual on-time gets scaled by the thermal-
 * history compensator in L2. */
#define FTP628_STROBE_BASE_US   700

/* Max continuous head temperature (°C×10) before we halt the job. */
#define FTP628_MAX_HEAD_C10     700

/* Motor step spec: 200 full-steps/rev, driver at 1/8 microsteps, and
 * a 12 mm platen roller in the reference head give:
 *   circumference = π × 12 ≈ 37.7 mm/rev
 *   microsteps/rev = 200 × 8 = 1600
 *   mm/microstep   = 37.7 / 1600 ≈ 0.0236 mm
 * That's finer than the head pitch (0.125 mm). We drive 5 microsteps
 * per row so paper advances ~0.118 mm — close to but slightly less
 * than the dot pitch, which biases toward slightly overlapping rows
 * to hide banding. */
#define FTP628_MICROSTEPS_PER_ROW 5

/* Boost head rail before printing: raise 3.7 V cell to 7.4 V @ 2 A */
#define FTP628_HEAD_RAIL_MV       7400

/* ------------------------------------------------------------------ */
/* Driver context                                                      */
/* ------------------------------------------------------------------ */

struct printhead_ctx_s {
    uint8_t  ready;
    uint8_t  head_powered;
    uint8_t  cutter_fitted;    /* 1 for FTP-628MCL103 */
    int16_t  last_thermistor_c10;
    uint32_t rows_printed;
};

static struct printhead_ctx_s g_ctx;

printhead_ctx_t *printhead_default(void) { return &g_ctx; }

/* ------------------------------------------------------------------ */
/* Zephyr / HAL glue (replace with actual driver calls at M1)          */
/* ------------------------------------------------------------------ */

static inline void spi_write_row(const uint8_t *row, size_t len)
{
    /* TODO(printhead-tune): use zephyr `spi_write` on SPI2 @ 4 MHz.
     * Head expects 384 bits MSB-first, latched by `LAT` after full row.
     */
    (void)row; (void)len;
}

static inline void gpio_pulse_latch(void)
{
    /* Pulse LAT low for ≥ 200 ns then high; the FTP-628 latches on rising edge. */
}

static inline void gpio_strobe_group(uint8_t group, uint32_t on_us)
{
    /* Assert STBn for `on_us` microseconds, then deassert. Only one
     * strobe group active at a time to keep peak head current inside
     * the 2 A budget on the 7.4 V rail. */
    (void)group; (void)on_us;
}

static inline void gpio_head_power(uint8_t on)
{
    /* High-side P-FET on Vhead rail. */
    (void)on;
}

static inline void stepper_step(uint32_t microsteps)
{
    /* DRV8837 STEP/DIR at 8 kHz (125 µs/microstep) so a full row's
     * 5 microsteps take ~625 µs and comfortably overlap with the
     * ~2.5 ms row print time. */
    (void)microsteps;
}

static inline int adc_read_thermistor_c10(int16_t *out)
{
    /* Read the NTC divider tied to the on-head thermistor; convert via
     * the vendor's B-value table. Placeholder returns 25.0 °C. */
    *out = 250;
    return 0;
}

static inline int gpio_paper_out_asserted(void)
{
    /* Photointerrupter across the platen. Active-low with a 10k pullup. */
    return 0;
}

/* ------------------------------------------------------------------ */
/* L1 API implementation                                               */
/* ------------------------------------------------------------------ */

printhead_result_t printhead_init(printhead_ctx_t *ctx)
{
    if (!ctx) return PRINTHEAD_ERR_BAD_ARG;
    memset(ctx, 0, sizeof(*ctx));
    ctx->ready = 1;
    ctx->cutter_fitted = 0; /* TODO: set at build time via KConfig for -103 */
    return PRINTHEAD_OK;
}

static inline void head_power_up_if_needed(printhead_ctx_t *ctx)
{
    if (!ctx->head_powered) {
        gpio_head_power(1);
        /* Datasheet: give the boost + head 1 ms to settle before the
         * first strobe. */
        ctx->head_powered = 1;
    }
}

printhead_result_t printhead_row(printhead_ctx_t *ctx,
                                 const uint8_t *row, size_t len)
{
    if (!ctx || !ctx->ready)      return PRINTHEAD_ERR_NOT_READY;
    if (!row || len != FTP628_ROW_BYTES) return PRINTHEAD_ERR_BAD_ARG;
    if (gpio_paper_out_asserted()) return PRINTHEAD_ERR_PAPER_OUT;

    int16_t temp_c10;
    if (adc_read_thermistor_c10(&temp_c10) != 0)
        return PRINTHEAD_ERR_HW;
    if (temp_c10 > FTP628_MAX_HEAD_C10)
        return PRINTHEAD_ERR_OVERHEAT;

    ctx->last_thermistor_c10 = temp_c10;
    head_power_up_if_needed(ctx);

    spi_write_row(row, len);
    gpio_pulse_latch();

    /* Walk the 7 strobe groups. In a production driver the
     * per-group on-time is derated by temperature and by the L2
     * thermal-history mask. */
    for (uint8_t g = 0; g < FTP628_STROBE_GROUPS; g++) {
        uint32_t on_us = FTP628_STROBE_BASE_US;
        /* TODO(printhead-tune): apply thermal compensation table. */
        gpio_strobe_group(g, on_us);
    }

    stepper_step(FTP628_MICROSTEPS_PER_ROW);
    ctx->rows_printed++;
    return PRINTHEAD_OK;
}

printhead_result_t printhead_text_line(printhead_ctx_t *ctx, const char *text)
{
    (void)ctx; (void)text;
    /* Thermal head is fully bitmapped; text is rasterized in L2. */
    return PRINTHEAD_ERR_UNSUPPORTED;
}

printhead_result_t printhead_feed(printhead_ctx_t *ctx, uint32_t microsteps)
{
    if (!ctx || !ctx->ready) return PRINTHEAD_ERR_NOT_READY;
    stepper_step(microsteps);
    return PRINTHEAD_OK;
}

printhead_result_t printhead_thermistor_c10(printhead_ctx_t *ctx,
                                            int16_t *out_c10)
{
    if (!ctx || !ctx->ready || !out_c10) return PRINTHEAD_ERR_BAD_ARG;
    return (adc_read_thermistor_c10(out_c10) == 0) ? PRINTHEAD_OK
                                                   : PRINTHEAD_ERR_HW;
}

printhead_result_t printhead_cut(printhead_ctx_t *ctx)
{
    if (!ctx || !ctx->ready)      return PRINTHEAD_ERR_NOT_READY;
    if (!ctx->cutter_fitted)      return PRINTHEAD_ERR_UNSUPPORTED;
    /* TODO(printhead-tune): pulse CUT solenoid for ~150 ms; monitor
     * the cutter home sensor and abort if it doesn't return. */
    return PRINTHEAD_OK;
}

void printhead_suspend(printhead_ctx_t *ctx)
{
    if (!ctx) return;
    gpio_head_power(0);
    ctx->head_powered = 0;
}

uint32_t printhead_caps(printhead_ctx_t *ctx)
{
    uint32_t caps = PRINTHEAD_CAP_BITMAP;
    if (ctx && ctx->cutter_fitted) caps |= PRINTHEAD_CAP_CUT;
    return caps;
}
