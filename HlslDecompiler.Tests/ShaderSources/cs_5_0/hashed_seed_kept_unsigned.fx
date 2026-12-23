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
	uint t6 = t4 ^ (t4 >> 16);
	bool t7 = 0 >= t1 - dt;
	float3 t8 = dt * gravity + (t7 ? 0 : t5);
	uint t9 = t7 ? t6 : t2;
	particles[sv_dispatchthreadid.x].pos = t8 * dt + (t7 ? 0.0009765625 * float3((float)(t6 & 1023), (float2)uint2((t6 >> 10) & 1023, t6 >> 20)) : t0);
	particles[sv_dispatchthreadid.x].life = t7 ? 0.00392156886 * (float)(t6 & 255) + 1 : t1 - dt;
	particles[sv_dispatchthreadid.x].vel = t8;
	particles[sv_dispatchthreadid.x].seed = t9;
}
