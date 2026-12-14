shader_type canvas_item;
render_mode blend_add, unshaded;

// Card space, with the middle of the top edge at (0, 0).
uniform float age = 0.0;
uniform float hold = 0.0;
uniform float opening = 0.0;
uniform float sweep = 0.0;
uniform float hover = 0.0;
uniform float release_time = -1.0;
uniform vec4 portrait = vec4(-125.0, 41.0, 250.0, 190.0);

const vec3 honey = vec3(1.0, 0.48, 0.13);
const vec3 silk = vec3(1.0, 0.83, 0.54);
const vec3 dusk = vec3(0.38, 0.37, 0.95);

float bell(float x) {
    return exp(-x * x);
}

float value(float x) {
    float f = fract(x * 0.1031);
    f *= f + 33.33;
    return fract(f * (f + f));
}

float noise1(float x) {
    float i = floor(x);
    return mix(value(i), value(i + 1.0), smoothstep(0.0, 1.0, fract(x)));
}

// A narrow reflection rolls over the curved, painted metal only.
vec3 reflection(vec2 p) {
    vec2 q = ((p - portrait.xy) / portrait.zw - vec2(0.47, 0.39)) * vec2(250.0, 190.0);
    vec2 uv = vec2(dot(q, vec2(0.788, -0.616)), dot(q, vec2(0.616, 0.788))) / vec2(59.0, 34.0);
    float edge = dot(uv, uv);
    float band = uv.x + 0.23 * uv.y * uv.y - mix(-1.45, 1.45, sweep);
    float mask = 1.0 - smoothstep(0.81, 1.0, edge);
    return mask * (silk * (0.47 * bell(band * 9.0) + 0.18 * bell((band + 0.24) * 24.0))
                   + honey * 0.22 * bell(band * 2.8));
}

// Soft light falls away from the actual silhouette. The top stays warm as the
// card lifts away from the hand and picks up a cooler reflection underneath.
vec3 backlight(vec2 p, float edge) {
    float height = clamp(p.y / 422.0, 0.0, 1.0);
    float drift = p.x * 0.009 + p.y * 0.014 + age * 1.42;
    float ripple = noise1(drift) * 0.64 + noise1(2.3 * drift - age * 0.9) * 0.36;
    float lift = max(opening, hold);
    float warmth = 1.0 - smoothstep(0.22, 0.92, height);
    vec3 tint = mix(dusk, honey, warmth);
    vec3 rim = mix(vec3(0.56, 0.78, 1.0), silk, warmth);
    float spread = 38.0 + lift * (32.0 + 28.0 * ripple);
    vec3 glow = tint * (0.16 + 0.25 * ripple) * exp(-edge / spread);
    glow += rim * (0.17 + 0.32 * ripple) * exp(-edge / 13.0);
    // Let the soft reflection spread across the two shoulders, then fade into the board.
    float x = p.x / 186.0;
    float crown = bell(x) * bell((p.y + 8.0) / (35.0 + 54.0 * lift));
    glow += mix(honey, silk, 0.20 + 0.32 * ripple) * crown * (0.51 + 0.11 * opening);
    glow *= lift * (1.0 - smoothstep(145.0, 238.0, edge));
    float y = p.y - 438.0 - 13.0 * x * x;
    glow += hold * vec3(0.38, 0.55, 1.0) * bell(x) * (0.20 * bell(y / 59.0) + 0.24 * bell(y / 4.0));
    return glow;
}

void fragment() {
    vec2 p = (UV - 0.5) * 900.0 + vec2(0.0, 211.0);
    vec2 q = abs(p - vec2(0.0, 211.0)) - vec2(132.0, 193.0);
    float dist = length(max(q, vec2(0.0))) + min(max(q.x, q.y), 0.0) - 18.0;
    vec3 emission = vec3(0.0);
    if (dist > -4.0 && dist < 240.0 && (hold > 0.0 || opening > 0.0)) {
        emission = backlight(p, max(dist, 0.0)) * smoothstep(-4.0, 4.0, dist);
    } else if (dist < -4.0 && sweep > 0.0 && sweep < 1.0) {
        emission = reflection(p);
    }
    // A brief reflection follows the lip of the frame, clear of the cost and title.
    if (opening > 0.0) {
        float polish = p.x - mix(-235.0, 235.0, sweep);
        emission += silk * opening * bell(p.y / 8.0) * bell(dist / 14.0)
                    * (0.51 * bell(polish / 54.0) + 0.22 * bell((polish + 43.0) / 8.0));
    }
    // The outer bevel catches the light first when the player inspects the card.
    if (hover > 0.0) {
        float stripe = (p.y + 0.32 * p.x - mix(495.0, -110.0, sweep)) / 66.0;
        emission += hover * (honey * 0.23 * bell(dist / 36.0) +
                    silk * bell(stripe) * (0.7 * bell(dist / 12.0) + 0.29 * bell(dist / 61.0)));
    }
    if (release_time >= 0.0) {
        float impact = smoothstep(0.0, 0.07, release_time) * (1.0 - smoothstep(0.07, 0.30, release_time));
        float slash = p.y + 0.58 * p.x - mix(-96.0, 590.0, smoothstep(0.0, 0.26, release_time));
        float card = (1.0 - smoothstep(-4.0, 6.0, dist)) * smoothstep(47.0, 78.0, p.y);
        float art = 1.0 - 0.68 * smoothstep(205.0, 240.0, p.y);
        emission += impact * (mix(honey, silk, 0.44) * (0.42 * bell(dist / 15.0) + 0.17 * bell(dist / 67.0))
                    + card * art * (silk * (0.49 * bell(slash / 32.0) + 0.34 * bell((slash - 64.0) / 7.0))
                    + honey * 0.20 * bell(slash / 124.0)));
    }
    COLOR = vec4(emission, 1.0);
}
