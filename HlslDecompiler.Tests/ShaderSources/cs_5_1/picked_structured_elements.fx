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
	Particle t0 = pools[source][sv_dispatchthreadid.x];
	pools[target][sv_dispatchthreadid.x] = t0;
	uint t1 = sv_dispatchthreadid.x + 1;
	pools[source][t1].age += dt;
	if ((t0.flags & 1) != 0) {
		spawned[queue].Append(t0);
	}
}
