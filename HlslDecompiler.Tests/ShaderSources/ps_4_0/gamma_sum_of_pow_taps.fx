cbuffer cb : register(b0)
{
	float2 texel;
};

SamplerState s;
Texture2D tex;

float4 main(float2 texcoord : TEXCOORD) : SV_Target
{
	float4 t0 = 0;
	[unroll]
	for (int i = -2; i < 3; i++) {
		t0 += pow(abs(tex.Sample(s, float2(i, 0) * texel + texcoord)), 2.20000005);
	}
	return 0.200000003 * t0;
}
