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
	float4 o;

	float4 r0;
	float4 r1;
	float4 r2;
	float4 r3;
	r0 = transpose(bones[i.blendindices.y])[0];
	r1.xyz = i.position.xyz;
	r1.w = 1;
	r0.x = dot(r1, r0);
	r2 = transpose(bones[i.blendindices.y])[1];
	r0.y = dot(r1, r2);
	r2 = transpose(bones[i.blendindices.y])[2];
	r0.z = dot(r1, r2);
	r2 = transpose(bones[i.blendindices.y])[3];
	r0.w = dot(r1, r2);
	r0 = r0 * i.blendweight.y;
	r2 = transpose(bones[i.blendindices.x])[0];
	r2.x = dot(r1, r2);
	r3 = transpose(bones[i.blendindices.x])[1];
	r2.y = dot(r1, r3);
	r3 = transpose(bones[i.blendindices.x])[2];
	r2.z = dot(r1, r3);
	r3 = transpose(bones[i.blendindices.x])[3];
	r2.w = dot(r1, r3);
	r0 = r2 * i.blendweight.x + r0;
	r2 = transpose(bones[i.blendindices.z])[0];
	r2.x = dot(r1, r2);
	r3 = transpose(bones[i.blendindices.z])[1];
	r2.y = dot(r1, r3);
	r3 = transpose(bones[i.blendindices.z])[2];
	r2.z = dot(r1, r3);
	r3 = transpose(bones[i.blendindices.z])[3];
	r2.w = dot(r1, r3);
	r0 = r2 * i.blendweight.z + r0;
	r2 = transpose(bones[i.blendindices.w])[0];
	r2.x = dot(r1, r2);
	r3 = transpose(bones[i.blendindices.w])[1];
	r2.y = dot(r1, r3);
	r3 = transpose(bones[i.blendindices.w])[2];
	r2.z = dot(r1, r3);
	r3 = transpose(bones[i.blendindices.w])[3];
	r2.w = dot(r1, r3);
	r0 = r2 * i.blendweight.w + r0;
	o.x = dot(r0, transpose(viewProj)[0]);
	o.y = dot(r0, transpose(viewProj)[1]);
	o.z = dot(r0, transpose(viewProj)[2]);
	o.w = dot(r0, transpose(viewProj)[3]);

	return o;
}
