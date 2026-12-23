cbuffer C : register(b0)
{
	float dt;
};

struct P
{
	float3 pos;
	float life;
	float3 vel;
	uint flags;
};

RWStructuredBuffer<P> ps : register(u0);
AppendStructuredBuffer<P> alive : register(u1);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	P t0 = ps[sv_dispatchthreadid.x];
	t0.vel.y += -9.80000019 * dt;
	t0.pos += t0.vel * dt;
	t0.life -= dt;
	t0.flags = t0.flags | (t0.life < 0 ? 2 : 0);
	ps[sv_dispatchthreadid.x] = t0;
	if (t0.life > 0) {
		alive.Append(t0);
	}
}
