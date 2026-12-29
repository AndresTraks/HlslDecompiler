cbuffer cb : register(b0)
{
	float4x4 viewProj;
	float4 dq[128];
};

struct VS_IN
{
	float3 position : POSITION;
	uint2 blendindices : BLENDINDICES;
	float2 blendweight : BLENDWEIGHT;
};

float4 main(VS_IN i) : SV_Position
{
	uint2 t0 = i.blendindices * 2;
	bool t1 = dot(dq[t0.x], dq[t0.y]) < 0;
	float4 t2 = i.blendweight.x * dq[t0.x] + i.blendweight.y * (t1 ? -dq[t0.y] : dq[t0.y]);
	float t3 = length(t2);
	float4 t4 = t2 / t3;
	uint2 t5 = (i.blendindices << 1) | 1;
	float4 t6 = (i.blendweight.x * dq[t5.x] + i.blendweight.y * (t1 ? -dq[t5.y] : dq[t5.y])) / t3;
	float3 t7 = 2 * cross(t4.xyz, t4.w * i.position + cross(t4.xyz, i.position)) + i.position + 2 * (t4.w * t6.xyz - t4.xyz * t6.w + cross(t4.xyz, t6.xyz));
	return mul(float4(t7, 1), viewProj);
}
