StructuredBuffer<double2> input : register(t0);
RWStructuredBuffer<double2> output : register(u0);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	double t0 = input[sv_dispatchthreadid.x].y;
	double2 t1 = input[sv_dispatchthreadid.x].yx;
	output[sv_dispatchthreadid.x] = double2(t1.x * t1.x, t0 + t1.y);
}
