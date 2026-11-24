StructuredBuffer<uint2> b : register(t0);
RWStructuredBuffer<double> o : register(u0);

[numthreads(32, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	uint2 t0 = b[sv_dispatchthreadid.x];
	double t1 = asdouble(t0.x, t0.y);
	o[sv_dispatchthreadid.x] = 0 < t1 ? t1 * 3 : asdouble(t0.y, t0.x);
}
