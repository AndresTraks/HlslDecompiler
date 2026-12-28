StructuredBuffer<float> src : register(t0);
RWStructuredBuffer<double> acc : register(u0);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	double t0 = (double)(src[sv_dispatchthreadid.x + 1]);
	double t1 = (double)(src[sv_dispatchthreadid.x]);
	acc[sv_dispatchthreadid.x] = (t1 - t0) * 0.5 + t0 * t1;
}
