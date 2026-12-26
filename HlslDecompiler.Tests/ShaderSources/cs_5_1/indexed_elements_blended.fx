cbuffer Sim : register(b0)
{
	float blend;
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
	Particle t0 = pools[dst][sv_dispatchthreadid.x];
	float3 t1 = pools[src][sv_dispatchthreadid.x].pos;
	t0.pos = lerp(t1, t0.pos, blend);
	float t2 = pools[src][sv_dispatchthreadid.x].life;
	t0.life = max(t0.life, t2);
	float3 t3 = pools[src][sv_dispatchthreadid.x].vel;
	t0.vel = lerp(t3, t0.vel, blend);
	pools[dst][sv_dispatchthreadid.x] = t0;
}
