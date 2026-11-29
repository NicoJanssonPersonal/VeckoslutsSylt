shader_type spatial;

#include "res://shaders/lawn_noise.gdshaderinc"

uniform bool has_noise = false;
uniform bool use_gradient = false;
uniform sampler2D lawn_gradient : source_color, repeat_disable;

uniform float poison_amount : hint_range(0.0, 1.0) = 0.0;
uniform float patch_size = 8.0;
uniform float survival_threshold : hint_range(0.0, 1.0) = 0.42;
uniform float edge_feather : hint_range(0.01, 0.5) = 0.22;
uniform float max_blade_height = 1.0;
uniform vec2 blade_xz_offset = vec2(0.0);
uniform bool invert_mask = false;
uniform vec3 fallback_color : source_color = vec3(0.13, 0.38, 0.08);

varying float v_height_t;
varying float v_uv_x;

void vertex() {
    if (!has_noise) {
        VERTEX = vec3(0.0);
        v_height_t = 0.0;
        v_uv_x = 0.01;
    } else {
        vec3 blade_world_pos = (MODEL_MATRIX * vec4(blade_xz_offset.x, 0.0, blade_xz_offset.y, 1.0)).xyz;
        float patch_value = eval_lawn_patch(blade_world_pos.xz, patch_size, poison_amount);
        v_uv_x = clamp(patch_value, 0.01, 0.99);

        float base_visibility = invert_mask ? patch_value : (1.0 - patch_value);
        float dither = (hash12(blade_world_pos.xz * 19.7) - 0.5) * 0.06;
        float visibility = base_visibility + dither;

        if (visibility <= survival_threshold) {
            VERTEX = vec3(0.0);
            v_height_t = 0.0;
        } else {
            float edge_t = smoothstep(survival_threshold, survival_threshold + edge_feather, visibility);
            v_height_t = clamp(VERTEX.y / max(max_blade_height, 0.001), 0.0, 1.0);
            VERTEX.xz *= mix(0.25, 1.0, edge_t);
            VERTEX.y *= mix(0.05, 1.1, edge_t);
        }
    }
}

void fragment() {
    vec3 col = use_gradient
        ? texture(lawn_gradient, vec2(v_uv_x, 0.5)).rgb
        : fallback_color;

    ALBEDO = col * mix(0.85, 1.1, v_height_t);
    ROUGHNESS = 1.0;
    SPECULAR = 0.0;
}
