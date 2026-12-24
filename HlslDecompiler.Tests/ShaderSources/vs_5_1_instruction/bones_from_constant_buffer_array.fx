struct Bone
{
	float4x4 m;
};

ConstantBuffer<Bone> bones[16] : register(b0, space1);

struct VS_IN
{
	float4 position : POSITION;
	uint2 blendindices : BLENDINDICES;
	float blendweight : BLENDWEIGHT;
};

float4 main(VS_IN i) : SV_Position
{
	float4 o;

	int4 r0;
	float4 r1;
	float4 r2;
	r0.x = i.blendindices.x;
	r1.x = dot(i.position, transpose(bones[r0.x].m)[0]);
	r1.y = dot(i.position, transpose(bones[r0.x].m)[1]);
	r1.z = dot(i.position, transpose(bones[r0.x].m)[2]);
	r1.w = dot(i.position, transpose(bones[r0.x].m)[3]);
	r0.x = i.blendindices.y;
	r2.x = dot(i.position, transpose(bones[r0.x].m)[0]);
	r2.y = dot(i.position, transpose(bones[r0.x].m)[1]);
	r2.z = dot(i.position, transpose(bones[r0.x].m)[2]);
	r2.w = dot(i.position, transpose(bones[r0.x].m)[3]);
	r0.x = asint(-(i.blendweight) + 1);
	r0 = asint(asfloat(r0.x) * r2);
	r0 = asint(r1 * i.blendweight + asfloat(r0));
	r1.x = dot(i.position, transpose(bones[3].m)[0]);
	r1.y = dot(i.position, transpose(bones[3].m)[1]);
	r1.z = dot(i.position, transpose(bones[3].m)[2]);
	r1.w = dot(i.position, transpose(bones[3].m)[3]);
	o = asfloat(r0) + r1;

	return o;
}
