cbuffer Cam : register(b0)
{
	float4x4 viewProj;
};

StructuredBuffer<float4x4> bones : register(t0);

struct VS_IN
{
	float3 position : POSITION;
	uint4 blendindices : BLENDINDICES;
	float4 blendweight : BLENDWEIGHT;
};

float4 main(VS_IN i) : SV_Position
{
	float4 t0 = 0;
	[unroll]
	for (int i_ = 0; i_ < 4; i_++) {
		t0 += i.blendweight[i_] * mul(float4(i.position, 1), bones[i.blendindices[i_]]);
	}
	return mul(t0, viewProj);
}
