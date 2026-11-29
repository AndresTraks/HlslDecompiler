SamplerState layers_0_filter : register(s1);
SamplerState layers_1_filter : register(s2);
Texture2D layers_0_map : register(t2);
Texture2D layers_1_map : register(t3);

float4 main(float2 uv : UV) : SV_Target
{
	float4 o;

	float4 r0;
	float4 r1;
	r0 = layers_0_map.Sample(layers_0_filter, uv.xy);
	r1 = layers_1_map.Sample(layers_1_filter, uv.xy);
	o = r0 + r1;

	return o;
}
