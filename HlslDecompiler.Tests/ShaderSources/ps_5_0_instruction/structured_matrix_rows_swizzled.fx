StructuredBuffer<float3x3> rotations : register(t0);

struct PS_IN
{
	float3 direction : DIRECTION;
	nointerpolation uint index : INDEX;
};

float4 main(PS_IN i) : SV_Target
{
	float4 o;

	float3 r0;
	float3 r1;
	float3 r2;
	float3 r3;
	o.w = 1;
	r0 = transpose(rotations[i.index])[0].yxz;
	r1.x = r0.y;
	r2 = transpose(rotations[i.index])[1].xzy;
	r1.y = r2.x;
	r3 = transpose(rotations[i.index])[2];
	r1.z = r3.x;
	o.x = dot(r1.xyz, i.direction.xyz);
	r2.x = r0.z;
	r0.y = r2.z;
	r0.z = r3.y;
	r2.z = r3.z;
	o.z = dot(r2.xyz, i.direction.xyz);
	o.y = dot(r0.xyz, i.direction.xyz);

	return o;
}
