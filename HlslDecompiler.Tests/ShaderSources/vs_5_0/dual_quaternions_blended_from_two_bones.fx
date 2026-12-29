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
	float4 t1 = i.blendweight.x * dq[t0.x] + i.blendweight.y * (dot(dq[t0.x], dq[t0.y]) < 0 ? -dq[t0.y] : dq[t0.y]);
	float t2 = length(t1);
	float4 t3 = t1 / t2;
	uint2 t4 = (i.blendindices << 1) | 1;
	float4 t5 = (i.blendweight.x * dq[t4.x] + i.blendweight.y * (dot(dq[t0.x], dq[t0.y]) < 0 ? -dq[t4.y] : dq[t4.y])) / t2;
	float3 t6 = 2 * cross(t3.xyz, t3.w * i.position + cross(t3.xyz, i.position)) + i.position + 2 * (t3.w * t5.xyz - t3.xyz * t5.w + cross(t3.xyz, t5.xyz));
	return mul(float4(t6, 1), viewProj);
}
