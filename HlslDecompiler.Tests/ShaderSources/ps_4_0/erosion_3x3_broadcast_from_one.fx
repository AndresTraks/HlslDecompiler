cbuffer cb : register(b0)
{
	float2 texel;
};

SamplerState s;
Texture2D<float> tex;

float4 main(float2 texcoord : TEXCOORD) : SV_Target
{
	float4 t0 = 1;
	[unroll]
	for (int i = -1; i < 2; i++) {
		[unroll]
		for (int j = -1; j < 2; j++) {
			t0 = min(t0, tex.Sample(s, float2(j, i) * texel + texcoord));
		}
	}
	return t0;
}
