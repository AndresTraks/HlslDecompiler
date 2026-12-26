cbuffer Sim : register(b0)
{
	float dt;
	uint src;
	uint dst;
};

struct Particle
{
	float3 pos;
	float life;
	float3 vel;
	float size;
};

RWStructuredBuffer<Particle> pools[3] : register(u0, space2);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	Particle t0 = pools[src][sv_dispatchthreadid.x];
	t0.pos += t0.vel * dt;
	t0.life -= dt;
	pools[dst][sv_dispatchthreadid.x] = t0;
	pools[src][sv_dispatchthreadid.x].life = 0;
}
