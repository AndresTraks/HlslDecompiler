float2x3 a;

struct E
{
	float2x3 m;
	float s;
};

RWStructuredBuffer<E> buf : register(u0);

[numthreads(4, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	int2 r0;
	float4 r1;
	r0.x = asint((float)(uint)sv_dispatchthreadid.x);
	r1.xy = asfloat(r0.xx) * transpose(a)[0].xy;
	r1.zw = asfloat(r0.xx) * transpose(a)[1].xy;
	r0 = asint(asfloat(r0.xx) * transpose(a)[2].xy);
	buf[sv_dispatchthreadid.x].m._m00_m10 = r1.xy;
	buf[sv_dispatchthreadid.x].m._m01_m11 = r1.zw;
	buf[sv_dispatchthreadid.x].m._m02_m12 = asfloat(r0.xy);
	r0.x = sv_dispatchthreadid.x + 4;
	buf[r0.x].m._m11 = transpose(a)[2].x;
	buf[sv_dispatchthreadid.x].s = 2;
}
