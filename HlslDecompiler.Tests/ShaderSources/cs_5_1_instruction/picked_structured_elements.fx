cbuffer C : register(b0)
{
	uint source;
	uint target;
	uint queue;
	float dt;
};

struct Particle
{
	float3 position;
	float age;
	float3 velocity;
	uint flags;
};

RWStructuredBuffer<Particle> pools[4] : register(u0, space1);
AppendStructuredBuffer<Particle> spawned[2] : register(u0, space2);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	int3 r0;
	float4 r1;
	int4 r2;
	r0.xy = int2(source, target);
	r1 = float4(pools[r0.x][sv_dispatchthreadid.x].position, pools[r0.x][sv_dispatchthreadid.x].age);
	r2 = int4(asint(pools[r0.x][sv_dispatchthreadid.x].velocity), pools[r0.x][sv_dispatchthreadid.x].flags);
	pools[r0.y][sv_dispatchthreadid.x].position = r1.xyz;
	pools[r0.y][sv_dispatchthreadid.x].age = r1.w;
	pools[r0.y][sv_dispatchthreadid.x].velocity = asfloat(r2.xyz);
	pools[r0.y][sv_dispatchthreadid.x].flags = r2.w;
	r0.y = sv_dispatchthreadid.x + 1;
	r0.z = asint(pools[r0.x][r0.y].age);
	r0.z = asint(asfloat(r0.z) + dt);
	pools[r0.x][r0.y].age = asfloat(r0.z);
	r0.x = r2.w & 1;
	if (r0.x != 0) {
		r0.x = queue;
		Particle appended0;
		appended0.position = r1.xyz;
		appended0.age = r1.w;
		appended0.velocity = asfloat(r2.xyz);
		appended0.flags = r2.w;
		spawned[r0.x].Append(appended0);
	}
}
