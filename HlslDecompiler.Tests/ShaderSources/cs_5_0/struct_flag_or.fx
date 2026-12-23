struct P
{
	float3 pos;
	float life;
	float3 vel;
	uint flags;
};

RWStructuredBuffer<P> ps : register(u0);

[numthreads(32, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	P t0 = ps[sv_dispatchthreadid.x];
	t0.life -= 0.0160000008;
	t0.pos = 0.0160000008 * t0.vel + t0.pos;
	t0.flags = t0.flags | (t0.life < 0 ? 1 : 0);
	ps[sv_dispatchthreadid.x] = t0;
}
