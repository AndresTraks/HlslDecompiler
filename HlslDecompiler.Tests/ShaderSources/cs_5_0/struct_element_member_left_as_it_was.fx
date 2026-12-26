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

RWStructuredBuffer<Particle> srcPool : register(u0);
RWStructuredBuffer<Particle> dstPool : register(u1);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	Particle t0 = dstPool[sv_dispatchthreadid.x];
	float3 t1 = srcPool[sv_dispatchthreadid.x].pos;
	t0.pos = lerp(t1, t0.pos, blend);
	float t2 = srcPool[sv_dispatchthreadid.x].life;
	t0.life = max(t0.life, t2);
	float3 t3 = srcPool[sv_dispatchthreadid.x].vel;
	t0.vel = lerp(t3, t0.vel, blend);
	dstPool[sv_dispatchthreadid.x] = t0;
}
