StructuredBuffer<float3x3> rotations : register(t0);

struct PS_IN
{
	float3 direction : DIRECTION;
	nointerpolation uint index : INDEX;
};

float4 main(PS_IN i) : SV_Target
{
	return float4(mul(rotations[i.index], i.direction), 1);
}
