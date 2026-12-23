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
	float3 t1;
	t1.y = -9.80000019 * dt + t0.vel.y;
	float3 t2 = float3(t0.vel.x, t1.y, t0.vel.z) * dt + t0.pos;
	float t3 = t0.life - dt;
	int t4 = t0.flags | (t3 < 0 ? 2 : 0);
	ps[sv_dispatchthreadid.x].pos = t2;
	ps[sv_dispatchthreadid.x].life = t3;
	ps[sv_dispatchthreadid.x].vel.y = t1.y;
	ps[sv_dispatchthreadid.x].flags = t4;
	if (t3 > 0) {
		P t5;
		t5.pos = t2;
		t5.life = t3;
		t5.vel = float3(t0.vel.x, t1.y, t0.vel.z);
		t5.flags = t4;
		alive.Append(t5);
	}
}
