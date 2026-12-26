cbuffer Sim : register(b0)
{
	float dt;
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
	int2 r0;
	float4 r1;
	float4 r2;
	float4 r3;
	r0 = int2(src, dst);
	r1 = float4(pools[r0.x][sv_dispatchthreadid.x].pos, pools[r0.x][sv_dispatchthreadid.x].life);
	r2 = float4(pools[r0.x][sv_dispatchthreadid.x].vel, pools[r0.x][sv_dispatchthreadid.x].size);
	r3.xyz = r2.xyz * dt + r1.xyz;
	r3.w = r1.w + -(dt);
	pools[r0.y][sv_dispatchthreadid.x].pos = r3.xyz;
	pools[r0.y][sv_dispatchthreadid.x].life = r3.w;
	pools[r0.y][sv_dispatchthreadid.x].vel = r2.xyz;
	pools[r0.y][sv_dispatchthreadid.x].size = r2.w;
	pools[r0.x][sv_dispatchthreadid.x].life = 0;
}
