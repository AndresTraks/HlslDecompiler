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
	float4 r0;
	int4 r1;
	r0 = float4(all[sv_dispatchthreadid.x].pos, all[sv_dispatchthreadid.x].life);
	r1.xyz = asint(r0.xyz + -(camPos.xyz));
	r1.w = (0 < r0.w) ? -1 : 0;
	r1.x = asint(dot(asfloat(r1.xyz), asfloat(r1.xyz)));
	r1.y = asint(maxDist * maxDist);
	r1.x = (asfloat(r1.x) < asfloat(r1.y)) ? -1 : 0;
	r1.x = r1.x & r1.w;
	if (r1.x != 0) {
		P appended0;
		appended0.pos = r0.xyz;
		appended0.life = r0.w;
		alive.Append(appended0);
	}
}
