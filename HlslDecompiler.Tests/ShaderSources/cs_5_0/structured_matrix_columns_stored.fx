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
	buf[sv_dispatchthreadid.x].m._m00_m10 = (float)sv_dispatchthreadid.x * transpose(a)[0].xy;
	buf[sv_dispatchthreadid.x].m._m01_m11 = (float)sv_dispatchthreadid.x * transpose(a)[1].xy;
	buf[sv_dispatchthreadid.x].m._m02_m12 = (float)sv_dispatchthreadid.x * transpose(a)[2].xy;
	buf[sv_dispatchthreadid.x + 4].m._m11 = a[0][2];
	buf[sv_dispatchthreadid.x].s = 2;
}
