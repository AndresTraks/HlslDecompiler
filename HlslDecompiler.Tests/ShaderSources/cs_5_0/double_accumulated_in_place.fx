RWStructuredBuffer<double> o : register(u0);

[numthreads(8, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	double t0 = 0;
	for (uint t1 = 0; t1 < sv_dispatchthreadid.x; t1++) {
		t0 += (double)t1 * 0.5;
	}
	o[sv_dispatchthreadid.x] = t0;
}
