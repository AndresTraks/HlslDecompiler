cbuffer C : register(b0)
{
	float2 texel;
	float4 weights[7];
};

SamplerState s;
Texture2D scene;

float4 main(float2 texcoord : TEXCOORD) : SV_Target
{
	float4 t0 = 0;
	[unroll]
	for (int i = -3; i < 4; i++) {
		t0 += scene.Sample(s, float2(i, 0) * texel + texcoord) * weights[i + 3].x;
	}
	return t0;
}
