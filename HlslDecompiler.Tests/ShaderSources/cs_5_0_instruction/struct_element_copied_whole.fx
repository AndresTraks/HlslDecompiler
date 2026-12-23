struct P
{
	float3 pos;
	float life;
	float3 vel;
	uint flags;
};

StructuredBuffer<P> src : register(t0);
RWStructuredBuffer<P> dst : register(u0);
AppendStructuredBuffer<P> keep : register(u1);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	float4 r0;
	int4 r1;
	int r2;
	r0 = float4(src[sv_dispatchthreadid.x].pos, src[sv_dispatchthreadid.x].life);
	r1 = int4(asint(src[sv_dispatchthreadid.x].vel), src[sv_dispatchthreadid.x].flags);
	r2 = r1.w & 1;
	if (r2.x != 0) {
		P appended0;
		appended0.pos = r0.xyz;
		appended0.life = r0.w;
		appended0.vel = asfloat(r1.xyz);
		appended0.flags = r1.w;
		keep.Append(appended0);
	}
	dst[sv_dispatchthreadid.x].pos = r0.xyz;
	dst[sv_dispatchthreadid.x].life = r0.w;
	dst[sv_dispatchthreadid.x].vel = asfloat(r1.xyz);
	dst[sv_dispatchthreadid.x].flags = r1.w;
}
