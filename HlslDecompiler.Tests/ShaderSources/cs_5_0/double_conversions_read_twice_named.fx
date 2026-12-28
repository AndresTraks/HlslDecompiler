cbuffer C : register(b0)
{
	float x;
	float y;
};

RWStructuredBuffer<double> acc : register(u0);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	float t0 = (float)sv_dispatchthreadid.x;
	double t1 = (double)(t0 + y);
	double t2 = (double)(t0 * x);
	acc[sv_dispatchthreadid.x] = (t2 - t1) * 0.5 + t1 * t2;
}
