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

	int4 r0;
	float4 r1;
	float4 r2;
	float4 r3;
	r0.xy = i.blendindices.xy << int2(2, 2);
	r1.x = transpose(dq[r0.x / 4])[0].x;
	r1.y = transpose(dq[r0.x / 4])[1].x;
	r1.z = transpose(dq[r0.x / 4])[2].x;
	r1.w = transpose(dq[r0.x / 4])[3].x;
	r2.x = transpose(dq[r0.y / 4])[0].x;
	r2.y = transpose(dq[r0.y / 4])[1].x;
	r2.z = transpose(dq[r0.y / 4])[2].x;
	r2.w = transpose(dq[r0.y / 4])[3].x;
	r0.z = asint(dot(r2, r1));
	r0.z = (asfloat(r0.z) < 0) ? -1 : 0;
	r1.x = transpose(dq[r0.y / 4])[0].y;
	r1.y = transpose(dq[r0.y / 4])[1].y;
	r1.z = transpose(dq[r0.y / 4])[2].y;
	r1.w = transpose(dq[r0.y / 4])[3].y;
	r1 = (r0.z != 0) ? -(r1) : r1;
	r2 = (r0.z != 0) ? -(r2) : r2;
	r3.x = i.blendweight.x * transpose(dq[r0.x / 4])[0].y;
	r3.y = i.blendweight.x * transpose(dq[r0.x / 4])[1].y;
	r3.z = i.blendweight.x * transpose(dq[r0.x / 4])[2].y;
	r3.w = i.blendweight.x * transpose(dq[r0.x / 4])[3].y;
	r1 = r1 * i.blendweight.y + r3;
	r3.x = i.blendweight.x * transpose(dq[r0.x / 4])[0].x;
	r3.y = i.blendweight.x * transpose(dq[r0.x / 4])[1].x;
	r3.z = i.blendweight.x * transpose(dq[r0.x / 4])[2].x;
	r3.w = i.blendweight.x * transpose(dq[r0.x / 4])[3].x;
	r0 = asint(r2 * i.blendweight.y + r3);
	r2.x = dot(asfloat(r0), asfloat(r0));
	r2.x = sqrt(r2.x);
	r1 = r1 / r2.x;
	r0 = asint(asfloat(r0) / r2.x);
	r2.xyz = asfloat(r0.xyz) * r1.www;
	r2.xyz = asfloat(r0.www) * r1.xyz + -(r2.xyz);
	r3.xyz = r1.yzx * asfloat(r0.zxy);
	r1.xyz = asfloat(r0.yzx) * r1.zxy + -(r3.xyz);
	r1.xyz = r1.xyz + r2.xyz;
	r2.xyz = asfloat(r0.xyz) * i.position.zxy;
	r2.xyz = asfloat(r0.zxy) * i.position.xyz + -(r2.xyz);
	r2.xyz = asfloat(r0.www) * i.position.yzx + r2.xyz;
	r3.xyz = asfloat(r0.zxy) * r2.xyz;
	r2.xyz = asfloat(r0.yzx) * r2.yzx + -(r3.xyz);
	r2.xyz = r2.xyz * float3(2, 2, 2) + i.position.xyz;
	r1.xyz = r1.xyz * float3(2, 2, 2) + r2.xyz;
	r1.w = 1;
	o.sv_position.x = dot(r1, transpose(viewProj)[0]);
	o.sv_position.y = dot(r1, transpose(viewProj)[1]);
	o.sv_position.z = dot(r1, transpose(viewProj)[2]);
	o.sv_position.w = dot(r1, transpose(viewProj)[3]);
	r1.xyz = asfloat(r0.xyz) * i.normal.zxy;
	r1.xyz = asfloat(r0.zxy) * i.normal.xyz + -(r1.xyz);
	r1.xyz = asfloat(r0.www) * i.normal.yzx + r1.xyz;
	r2.xyz = asfloat(r0.zxy) * r1.xyz;
	r0.xyz = asint(asfloat(r0.yzx) * r1.yzx + -(r2.xyz));
	o.normal = asfloat(r0.xyz) * float3(2, 2, 2) + i.normal.xyz;

	return o;
}
