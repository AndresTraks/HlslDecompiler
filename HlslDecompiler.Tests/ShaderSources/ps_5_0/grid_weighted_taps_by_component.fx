cbuffer C : register(b0)
{
	float2 texel;
	float4 kernel[3];
};

SamplerState s;
Texture2D scene;

float4 main(float2 texcoord : TEXCOORD) : SV_Target
{
	float4 t0 = 0;
	[unroll]
	for (int i = -1; i < 2; i++) {
		[unroll]
		for (int j = -1; j < 2; j++) {
			t0 += scene.Sample(s, float2(j, i) * texel + texcoord) * kernel[i + 1][j + 1];
		}
	}
	return t0;
}
