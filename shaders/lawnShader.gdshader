shader_type spatial;

uniform sampler2D lawn_gradient : source_color, repeat_disable;
uniform float poison_amount : hint_range(0.0, 1.0) = 0.0;
uniform float patch_size = 5.0; // World units per patch (smaller = more patches)

varying vec3 world_pos;

// Lightweight 2D value noise
float hash(vec2 p) {
    return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453123);
}

float noise(vec2 p) {
    vec2 i = floor(p);
    vec2 f = fract(p);
    vec2 u = f * f * (3.0 - 2.0 * f);
    return mix(
        mix(hash(i + vec2(0.0, 0.0)), hash(i + vec2(1.0, 0.0)), u.x),
        mix(hash(i + vec2(0.0, 1.0)), hash(i + vec2(1.0, 1.0)), u.x),
        u.y
    );
}

// Layered noise (FBM) for organic, ragged patch shapes
float fbm(vec2 p) {
    float value = 0.0;
    float amp = 0.5;
    for (int i = 0; i < 4; i++) {
        value += amp * noise(p);
        p *= 2.0;
        amp *= 0.5;
    }
    return value;
}

void vertex() {
    world_pos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
    // Sample organic noise in world space (returns ~0.0 to 1.0)
    float n = fbm(world_pos.xz / patch_size);

    // Remap so poison_amount = 0.0 is 100% healthy, and 1.0 is 100% poisoned
    float threshold = 1.0 - poison_amount;
    float patch_value = smoothstep(threshold - 0.15, threshold + 0.15, n);

    // Sample your GradientTexture1D (clamped away from edges to prevent wrapping)
    float uv_x = clamp(patch_value, 0.01, 0.99);
    ALBEDO = texture(lawn_gradient, vec2(uv_x, 0.5)).rgb;
}