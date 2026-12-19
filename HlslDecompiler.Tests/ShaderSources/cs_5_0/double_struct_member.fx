struct InputElement
{
	double low;
	double high;
};

struct OutputElement
{
	double low;
	double high;
};

StructuredBuffer<InputElement> input : register(t0);
RWStructuredBuffer<OutputElement> output : register(u0);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	double2 t0 = double2(input[sv_dispatchthreadid.x].low, input[sv_dispatchthreadid.x].high);
	output[sv_dispatchthreadid.x].low = t0.y - t0.x;
	output[sv_dispatchthreadid.x].high = t0.y / t0.x;
}
