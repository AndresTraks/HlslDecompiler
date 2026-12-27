cbuffer Cam : register(b0)
{
	float4x4 viewProj;
};

StructuredBuffer<float4x3> bones : register(t0);
StructuredBuffer<uint> influences : register(t1);

struct VS_IN
{
	float3 position : POSITION;
	uint blendindices : BLENDINDICES;
	uint blendcount : BLENDCOUNT;
};

float4 main(VS_IN i) : SV_Position
{
	float3 t0 = 0;
	for (uint t1 = 0; t1 < i.blendcount; t1++) {
		uint t2 = influences[t1 + i.blendindices];
		float t3 = 0.0000152590219 * (float)(t2 >> 16);
		t0 += t3 * mul(float4(i.position, 1), bones[t2 & 65535]);
	}
	return mul(float4(t0, 1), viewProj);
}
