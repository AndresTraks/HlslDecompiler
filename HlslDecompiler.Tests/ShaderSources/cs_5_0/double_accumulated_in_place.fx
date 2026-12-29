RWStructuredBuffer<double> o : register(u0);

[numthreads(8, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	double t0 = 0;
	for (uint i = 0; i < sv_dispatchthreadid.x; i++) {
		t0 += (double)i * 0.5;
	}
	o[sv_dispatchthreadid.x] = t0;
}
