cbuffer C : register(b0)
{
	float3 camPos;
	float maxDist;
};

struct P
{
	float3 pos;
	float life;
};

StructuredBuffer<P> all : register(t0);
AppendStructuredBuffer<P> alive : register(u0);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	P t0 = all[sv_dispatchthreadid.x];
	float3 t1 = t0.pos - camPos;
	if (dot(t1, t1) < maxDist * maxDist && t0.life > 0) {
		alive.Append(t0);
	}
}
