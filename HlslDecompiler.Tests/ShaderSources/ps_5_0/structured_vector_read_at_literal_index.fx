struct S
{
	float4 position;
	float4 velocity;
	float4 force;
};

RWStructuredBuffer<S> particles : register(u1);

float4 main(float4 sv_position : SV_Position) : SV_Target
{
	return particles[0].position + float4(1, 11, 1, 1) + particles[0].velocity + particles[0].force;
}
