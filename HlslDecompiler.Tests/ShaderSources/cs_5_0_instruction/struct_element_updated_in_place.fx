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
	int4 r0;
	float4 r1;
	int2 r2;
	r0 = asint(float4(ps[sv_dispatchthreadid.x].pos, ps[sv_dispatchthreadid.x].vel));
	r1.xy = asfloat(r0.zw) * dt + asfloat(r0.xy);
	r0.xy = (r1.xy < float2(0, 0)) ? -1 : 0;
	r2 = (bounds.xy < r1.xy) ? -1 : 0;
	r0.xy = r0.xy | r2.xy;
	r1.zw = (r0.xy != 0) ? asfloat(asint(-(asfloat(r0.zw)))) : asfloat(r0.zw);
	ps[sv_dispatchthreadid.x].pos = r1.xy;
	ps[sv_dispatchthreadid.x].vel = r1.zw;
}
