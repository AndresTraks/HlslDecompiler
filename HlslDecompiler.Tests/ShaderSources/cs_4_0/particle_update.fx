float4 simulation;

struct ParticlesElement
{
	float3 position;
	float life;
	float3 velocity;
	float size;
};

RWStructuredBuffer<ParticlesElement> particles : register(u0);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	ParticlesElement t0 = particles[sv_dispatchthreadid.x];
	t0.velocity.y -= simulation.x * simulation.y;
	t0.position = t0.velocity * simulation.x + t0.position;
	t0.life -= simulation.x;
	t0.size = t0.size * simulation.z;
	particles[sv_dispatchthreadid.x] = t0;
}
