cbuffer cb : register(b0)
{
	float4 weights[7];
};

SamplerState lin;
Texture2D tex;

float4 main(float2 texcoord : TEXCOORD) : SV_Target
{
	float4 t0 = 0;
	[unroll]
	for (int i = -3; i < 4; i++) {
		t0 += tex.SampleLevel(lin, texcoord, 0, int2(0, i)) * weights[i + 3].x;
	}
	return t0;
}
