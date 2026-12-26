cbuffer Sim : register(b0)
{
	float dt;
	float3 gravity;
	uint pool;
};

struct Particle
{
	float3 pos;
	float life;
	float3 vel;
	float size;
};

ByteAddressBuffer counts : register(t0, space1);
RWStructuredBuffer<Particle> pools[3] : register(u0, space2);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	if (sv_dispatchthreadid.x >= counts.Load(pool * 4)) return;
	Particle t0 = pools[pool][sv_dispatchthreadid.x];
	t0.vel += dt * gravity;
	t0.pos += t0.vel * dt;
	t0.life -= dt;
	pools[pool][sv_dispatchthreadid.x] = t0;
}
