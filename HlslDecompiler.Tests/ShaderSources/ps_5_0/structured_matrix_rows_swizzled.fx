StructuredBuffer<float3x3> rotations : register(t0);

struct PS_IN
{
	float3 direction : DIRECTION;
	nointerpolation uint index : INDEX;
};

float4 main(PS_IN i) : SV_Target
{
	float3 t0 = transpose(rotations[i.index])[0].yxz;
	float3 t1 = transpose(rotations[i.index])[1].xzy;
	float3 t2 = transpose(rotations[i.index])[2];
	return float4(t0.yxz * i.direction.x + t1.xzy * i.direction.y + t2 * i.direction.z, 1);
}
