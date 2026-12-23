cbuffer C : register(b0)
{
	float dt;
	float3 gravity;
	uint count;
};

struct Particle
{
	float3 pos;
	float life;
	float3 vel;
	uint seed;
};

RWStructuredBuffer<Particle> particles : register(u0);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	if (sv_dispatchthreadid.x >= count) return;
	float3 t0 = particles[sv_dispatchthreadid.x].pos;
	float t1 = particles[sv_dispatchthreadid.x].life;
	uint t2 = particles[sv_dispatchthreadid.x].seed;
	uint t3 = 2146121005 * (t2 ^ (t2 >> 16));
	uint t4 = 2221713035u * (t3 ^ (t3 >> 15));
	float3 t5 = particles[sv_dispatchthreadid.x].vel;
	float3 t6 = dt * gravity + (0 >= t1 - dt ? 0 : t5);
	uint t7 = 0 >= t1 - dt ? t4 ^ (t4 >> 16) : t2;
	uint t8 = t4 ^ (t4 >> 16);
	particles[sv_dispatchthreadid.x].pos = t6 * dt + (0 >= t1 - dt ? 0.0009765625 * float3((float)(t8 & 1023), (float2)uint2((t8 >> 10) & 1023, t8 >> 20)) : t0);
	particles[sv_dispatchthreadid.x].life = 0 >= t1 - dt ? 0.00392156886 * (float)(t8 & 255) + 1 : t1 - dt;
	particles[sv_dispatchthreadid.x].vel = t6;
	particles[sv_dispatchthreadid.x].seed = t7;
}
