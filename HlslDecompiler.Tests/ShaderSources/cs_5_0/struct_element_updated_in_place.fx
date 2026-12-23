cbuffer C : register(b0)
{
	float dt;
	float2 bounds;
};

struct P
{
	float2 pos;
	float2 vel;
};

RWStructuredBuffer<P> ps : register(u0);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	P t0 = ps[sv_dispatchthreadid.x];
	t0.pos += t0.vel * dt;
	t0.vel = bounds < t0.pos || t0.pos < 0 ? -t0.vel : t0.vel;
	ps[sv_dispatchthreadid.x] = t0;
}
