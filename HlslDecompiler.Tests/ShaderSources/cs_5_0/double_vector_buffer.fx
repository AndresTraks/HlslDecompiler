StructuredBuffer<double2> input : register(t0);
RWStructuredBuffer<double2> output : register(u0);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	double2 t0 = input[sv_dispatchthreadid.x].yx;
	double t1 = t0.x;
	output[sv_dispatchthreadid.x] = double2(t1 * t1, t0.y + t1);
}
