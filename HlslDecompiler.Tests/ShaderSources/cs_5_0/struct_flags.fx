float dt;

struct P
{
	float3 pos;
	float life;
	uint flags;
};

RWStructuredBuffer<P> ps : register(u0);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	float3 t0 = ps[sv_dispatchthreadid.x].pos;
	float t1 = ps[sv_dispatchthreadid.x].life;
	uint t2 = ps[sv_dispatchthreadid.x].flags;
	float t3 = t1 - dt;
	ps[sv_dispatchthreadid.x].pos = float3(0.5, -9.80000019, 0.25) * (t1 * dt) + t0;
	ps[sv_dispatchthreadid.x].life = t3;
	ps[sv_dispatchthreadid.x].flags = t3 < 0 ? t2 | 1 : t2;
}
