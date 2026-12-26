cbuffer Sim : register(b0)
{
	float dt;
	float3 gravity;
	uint pool;
};

struct Particle
{
	float3 pos;
	float life;
	float3 vel;
	float size;
};

ByteAddressBuffer counts : register(t0, space1);
RWStructuredBuffer<Particle> pools[3] : register(u0, space2);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	int r0;
	float4 r1;
	float4 r2;
	float4 r3;
	r0 = pool << 2;
	r0 = counts.Load(r0.x);
	r0 = (sv_dispatchthreadid.x >= (uint)r0.x) ? -1 : 0;
	if (r0.x != 0) {
		return;
	}
	r0 = pool;
	r1 = float4(pools[r0.x][sv_dispatchthreadid.x].pos, pools[r0.x][sv_dispatchthreadid.x].life);
	r2 = float4(pools[r0.x][sv_dispatchthreadid.x].vel, pools[r0.x][sv_dispatchthreadid.x].size);
	r2.xyz = gravity.xyz * dt + r2.xyz;
	r3.xyz = r2.xyz * dt + r1.xyz;
	r3.w = r1.w + -(dt);
	pools[r0.x][sv_dispatchthreadid.x].pos = r3.xyz;
	pools[r0.x][sv_dispatchthreadid.x].life = r3.w;
	pools[r0.x][sv_dispatchthreadid.x].vel = r2.xyz;
	pools[r0.x][sv_dispatchthreadid.x].size = r2.w;
}
