shader_type canvas_item;

uniform float fill_percent : hint_range(0.0, 1.0) = 1.0;

uniform vec4 color_green : source_color = vec4(0.2, 0.8, 0.2, 1.0);
uniform vec4 color_yellow : source_color = vec4(1.0, 0.8, 0.0, 1.0);
uniform vec4 color_red : source_color = vec4(0.9, 0.1, 0.1, 1.0);

uniform float color_blend : hint_range(0.001, 0.3) = 0.1;
uniform float fill_softness : hint_range(0.001, 0.1) = 0.01;

uniform float wave_amplitude : hint_range(0.0, 0.1) = 0.02;
uniform float wave_frequency : hint_range(1.0, 40.0) = 12.0;
uniform float wave_speed : hint_range(0.0, 10.0) = 2.0;

void fragment() {
    vec4 tex_color = texture(TEXTURE, UV);

    float b1 = smoothstep(0.3 - color_blend, 0.3 + color_blend, fill_percent);
    float b2 = smoothstep(0.8 - color_blend, 0.8 + color_blend, fill_percent);
    vec4 state_color = mix(mix(color_red, color_yellow, b1), color_green, b2);

    float wave = sin(UV.x * wave_frequency + TIME * wave_speed) * wave_amplitude;

    float threshold = 1.0 - fill_percent + wave;

    float soft = max(fill_softness, 0.0001);
    float filled = smoothstep(threshold - soft, threshold + soft, UV.y);

    vec3 rgb = mix(tex_color.rgb, state_color.rgb, filled);
    float alpha = tex_color.a * mix(1.0, state_color.a, filled);
    COLOR = vec4(rgb, alpha);
}