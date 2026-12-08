struct S
{
	float4 position;
	float4 velocity;
	float4 force;
};

RWStructuredBuffer<S> particles : register(u1);

float4 main(float4 sv_position : SV_Position) : SV_Target
{
	float4 o;

	float4 r0;
	float4 r1;
	r0 = particles[0].position;
	r0 = r0 + float4(1, 11, 1, 1);
	r1 = particles[0].velocity;
	r0 = r0 + r1;
	r1 = particles[0].force;
	o = r0 + r1;

	return o;
}
