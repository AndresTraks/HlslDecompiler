cbuffer cb : register(b0)
{
	float4x4 viewProj;
	float2x4 dq[64];
};

struct VS_IN
{
	float3 position : POSITION;
	uint4 blendindices : BLENDINDICES;
	float4 blendweight : BLENDWEIGHT;
};

float4 main(VS_IN i) : SV_Position
{
	float4 t0 = i.blendweight.x * dq[i.blendindices.x][0].wxyz;
	float4 t1 = i.blendweight.x * dq[i.blendindices.x][1].xwzy;
	[unroll]
	for (int j = 0; j < 3; j++) {
		uint t2 = i.blendindices.yzw[j];
		float t3 = dot(dq[t2][0], dq[i.blendindices.x][0]) < 0 ? -i.blendweight.yzw[j] : i.blendweight.yzw[j];
		t0 += t3 * dq[t2][0].wxyz;
		t1 += t3 * dq[t2][1].xwzy;
	}
	float t4 = length(t0.yzwx);
	float3 t5 = t0.yzw / t4;
	float3 t6 = 2 * cross(t5, i.position * (t0.x / t4) + cross(t5, i.position)) + i.position + 2 * (t0.x / t4 * (t1.xwz / t4) - t5 * (t1.y / t4) + cross(t5, t1.xwz / t4));
	return mul(float4(t6, 1), viewProj);
}
