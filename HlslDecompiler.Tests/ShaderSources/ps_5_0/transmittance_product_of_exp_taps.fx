cbuffer cb : register(b0)
{
	float2 stepUv;
	float stepLen;
};

SamplerState s;
Texture2D<float> density;

float4 main(float2 texcoord : TEXCOORD) : SV_Target
{
	float4 t0 = 1;
	[unroll]
	for (int i = 0; i < 6; i++) {
		t0 *= exp(-density.Sample(s, i * stepUv + texcoord) * stepLen);
	}
	return t0;
}
