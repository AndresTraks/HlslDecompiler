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
	for (int j = 0; j < 4; j++) {
		t0 += i.blendweight[j] * mul(float4(i.position, 1), bones[i.blendindices[j]]);
	}
	return mul(t0, viewProj);
}
