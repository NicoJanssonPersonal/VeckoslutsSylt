shader_type spatial;

#include "res://shaders/lawn_noise.gdshaderinc"

uniform sampler2D lawn_gradient : source_color, repeat_disable;
uniform float poison_amount : hint_range(0.0, 1.0) = 0.0;
uniform float patch_size = 8.0;

varying vec3 world_pos;

void vertex() {
    world_pos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
    float patch_value = eval_lawn_patch(world_pos.xz, patch_size, poison_amount);
    float uv_x = clamp(patch_value, 0.01, 0.99);
    ALBEDO = texture(lawn_gradient, vec2(uv_x, 0.5)).rgb;
    ROUGHNESS = 1.0;
    SPECULAR = 0.0;
}
