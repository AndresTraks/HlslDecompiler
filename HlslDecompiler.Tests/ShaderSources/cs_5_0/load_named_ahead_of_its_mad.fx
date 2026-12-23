cbuffer C : register(b0)
{
	float dt;
	float3 g;
	uint n;
};

struct P
{
	float3 pos;
	float life;
	float3 vel;
	uint flags;
};

RWStructuredBuffer<P> ps : register(u0);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	float3 t0 = ps[sv_dispatchthreadid.x].vel;
	uint t1 = sv_dispatchthreadid.x + n;
	float3 t2 = ps[t1].vel * dt + t0;
	float3 t3 = ps[t1].vel;
	ps[sv_dispatchthreadid.x].vel = t2;
	ps[t1].vel = t3 - t2 * dt;
}
