cbuffer Bones : register(b0)
{
	float4x4 bones[32];
	float4x4 viewProj;
};

struct VS_IN
{
	float3 position : POSITION;
	uint4 blendindices : BLENDINDICES;
	float4 blendweight : BLENDWEIGHT;
};

float4 main(VS_IN i) : SV_Position
{
	float4 o;

	int4 r0;
	float4 r1;
	float4 r2;
	float4 r3;
	r0 = i.blendindices << int4(2, 2, 2, 2);
	r1.xyz = i.position.xyz;
	r1.w = 1;
	r2.x = dot(r1, transpose(bones[r0.y / 4])[0]);
	r2.y = dot(r1, transpose(bones[r0.y / 4])[1]);
	r2.z = dot(r1, transpose(bones[r0.y / 4])[2]);
	r2.w = dot(r1, transpose(bones[r0.y / 4])[3]);
	r2 = r2 * i.blendweight.y;
	r3.x = dot(r1, transpose(bones[r0.x / 4])[0]);
	r3.y = dot(r1, transpose(bones[r0.x / 4])[1]);
	r3.z = dot(r1, transpose(bones[r0.x / 4])[2]);
	r3.w = dot(r1, transpose(bones[r0.x / 4])[3]);
	r2 = r3 * i.blendweight.x + r2;
	r3.x = dot(r1, transpose(bones[r0.z / 4])[0]);
	r3.y = dot(r1, transpose(bones[r0.z / 4])[1]);
	r3.z = dot(r1, transpose(bones[r0.z / 4])[2]);
	r3.w = dot(r1, transpose(bones[r0.z / 4])[3]);
	r2 = r3 * i.blendweight.z + r2;
	r3.x = dot(r1, transpose(bones[r0.w / 4])[0]);
	r3.y = dot(r1, transpose(bones[r0.w / 4])[1]);
	r3.z = dot(r1, transpose(bones[r0.w / 4])[2]);
	r3.w = dot(r1, transpose(bones[r0.w / 4])[3]);
	r0 = asint(r3 * i.blendweight.w + r2);
	o.x = dot(asfloat(r0), transpose(viewProj)[0]);
	o.y = dot(asfloat(r0), transpose(viewProj)[1]);
	o.z = dot(asfloat(r0), transpose(viewProj)[2]);
	o.w = dot(asfloat(r0), transpose(viewProj)[3]);

	return o;
}
