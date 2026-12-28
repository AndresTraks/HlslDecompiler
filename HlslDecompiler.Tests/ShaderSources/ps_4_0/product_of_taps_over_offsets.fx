cbuffer cb : register(b0)
{
	float4 offsets[5];
};

SamplerState s;
Texture2D tex;

float4 main(float2 texcoord : TEXCOORD) : SV_Target
{
	float4 t0 = 1;
	[unroll]
	for (int i = 0; i < 5; i++) {
		t0 *= tex.Sample(s, texcoord + offsets[i].xy);
	}
	return t0;
}
