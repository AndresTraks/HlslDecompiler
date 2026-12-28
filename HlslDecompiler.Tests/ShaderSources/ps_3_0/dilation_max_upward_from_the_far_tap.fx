float2 texel : register(c0);
sampler2D tex : register(s0);

float4 main(float2 texcoord : TEXCOORD) : COLOR
{
	float4 t0 = tex2D(tex, texcoord + float2(0, -4) * texel.xy);
	[unroll]
	for (int i = -3; i < 1; i++) {
		t0 = max(t0, tex2D(tex, float2(0, i) * texel + texcoord));
	}
	return t0;
}
