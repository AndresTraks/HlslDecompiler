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
	P t0 = ps[sv_dispatchthreadid.x];
	int t1 = sv_dispatchthreadid.x + n;
	t0.pos = t0.vel * dt + t0.pos;
	ps[t1] = t0;
}
