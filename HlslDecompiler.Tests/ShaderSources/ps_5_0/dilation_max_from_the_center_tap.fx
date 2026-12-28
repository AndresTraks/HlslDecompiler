cbuffer cb : register(b0)
{
	float2 texel;
};

SamplerState s;
Texture2D tex;

float4 main(float2 texcoord : TEXCOORD) : SV_Target
{
	float4 t0 = tex.Sample(s, texcoord);
	[unroll]
	for (int i = 1; i < 5; i++) {
		t0 = max(t0, tex.Sample(s, float2(i, 0) * texel + texcoord));
	}
	return t0;
}
