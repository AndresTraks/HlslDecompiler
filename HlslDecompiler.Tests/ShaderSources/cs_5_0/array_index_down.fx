struct S
{
	float f;
	int c[5];
};

StructuredBuffer<S> a : register(t0);
RWStructuredBuffer<S> o : register(u0);

[numthreads(16, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	uint t0 = sv_dispatchthreadid.y % 5;
	int t1 = a[sv_dispatchthreadid.x].c[4 - t0];
	o[sv_dispatchthreadid.x].c[t0] = t1 + (int)(a[sv_dispatchthreadid.x].f);
}
