cbuffer Bones : register(b0)
{
	float2x4 dq[64];
	float4x4 viewProj;
};

struct VS_IN
{
	float3 position : POSITION;
	float3 normal : NORMAL;
	uint4 blendindices : BLENDINDICES;
	float4 blendweight : BLENDWEIGHT;
};

struct VS_OUT
{
	float4 sv_position : SV_Position;
	float3 normal : NORMAL;
};

VS_OUT main(VS_IN i)
{
	VS_OUT o;

	float t0 = dot(dq[i.blendindices.y][0], dq[i.blendindices.x][0]);
	float4 t1 = i.blendweight.x * dq[i.blendindices.x][0] + i.blendweight.y * (t0 < 0 ? -dq[i.blendindices.y][0] : dq[i.blendindices.y][0]);
	float t2 = length(t1);
	float4 t3 = (i.blendweight.x * dq[i.blendindices.x][1] + i.blendweight.y * (t0 < 0 ? -dq[i.blendindices.y][1] : dq[i.blendindices.y][1])) / t2;
	float4 t4 = t1 / t2;
	float3 t5 = t4.w * i.position.yzx + cross(t4.yzx, i.position.yzx);
	float3 t6 = 2 * cross(t4.xyz, t5.zxy) + i.position + 2 * (t3.xyz * t4.w - t3.w * t4.xyz + cross(t4.xyz, t3.xyz));
	float3 t7 = t4.w * i.normal.yzx + cross(t4.yzx, i.normal.yzx);
	o.sv_position = mul(float4(t6, 1), viewProj);
	o.normal = 2 * cross(t4.xyz, t7.zxy) + i.normal;

	return o;
}
