cbuffer Skin : register(b0)
{
	float4x4 bones[48];
	float4x4 viewProj;
};

struct VS_IN
{
	float4 position : POSITION;
	float3 normal : NORMAL;
	uint4 blendindices : BLENDINDICES;
	float3 blendweight : BLENDWEIGHT;
};

struct VS_OUT
{
	float4 sv_position : SV_Position;
	float3 normal : NORMAL;
};

VS_OUT main(VS_IN i)
{
	VS_OUT o;

	float4 r0;
	int4 r1;
	float4 r2;
	float4 r3;
	r0.x = -(i.blendweight.x) + 1;
	r0.x = r0.x + -(i.blendweight.y);
	r0.x = r0.x + -(i.blendweight.z);
	r1 = i.blendindices << 2;
	r2 = i.blendweight.y * transpose(bones[r1.y / 4])[3];
	r2 = transpose(bones[r1.x / 4])[3] * i.blendweight.x + r2;
	r2 = transpose(bones[r1.z / 4])[3] * i.blendweight.z + r2;
	r2 = transpose(bones[r1.w / 4])[3] * r0.x + r2;
	r2.w = dot(i.position, r2);
	r3 = i.blendweight.y * transpose(bones[r1.y / 4])[0];
	r3 = transpose(bones[r1.x / 4])[0] * i.blendweight.x + r3;
	r3 = transpose(bones[r1.z / 4])[0] * i.blendweight.z + r3;
	r3 = transpose(bones[r1.w / 4])[0] * r0.x + r3;
	r2.x = dot(i.position, r3);
	o.normal.x = dot(i.normal.xyz, r3.xyz);
	r3 = i.blendweight.y * transpose(bones[r1.y / 4])[1];
	r3 = transpose(bones[r1.x / 4])[1] * i.blendweight.x + r3;
	r3 = transpose(bones[r1.z / 4])[1] * i.blendweight.z + r3;
	r3 = transpose(bones[r1.w / 4])[1] * r0.x + r3;
	r2.y = dot(i.position, r3);
	o.normal.y = dot(i.normal.xyz, r3.xyz);
	r3 = i.blendweight.y * transpose(bones[r1.y / 4])[2];
	r3 = transpose(bones[r1.x / 4])[2] * i.blendweight.x + r3;
	r3 = transpose(bones[r1.z / 4])[2] * i.blendweight.z + r3;
	r0 = transpose(bones[r1.w / 4])[2] * r0.x + r3;
	r2.z = dot(i.position, r0);
	o.normal.z = dot(i.normal.xyz, r0.xyz);
	o.sv_position.x = dot(r2, transpose(viewProj)[0]);
	o.sv_position.y = dot(r2, transpose(viewProj)[1]);
	o.sv_position.z = dot(r2, transpose(viewProj)[2]);
	o.sv_position.w = dot(r2, transpose(viewProj)[3]);

	return o;
}
