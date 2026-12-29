cbuffer cb : register(b0)
{
	float4 weights;
};

SamplerState samp;
Texture2DArray layers;

float4 main(float2 texcoord : TEXCOORD) : SV_Target
{
	float4 t0 = 0;
	[loop]
	for (int i = 0; i < 4; i++) {
		float4 t2 = layers.Sample(samp, float3(texcoord, (float)i));
		t0 += t2 * weights[i];
	}
	return t0;
}
