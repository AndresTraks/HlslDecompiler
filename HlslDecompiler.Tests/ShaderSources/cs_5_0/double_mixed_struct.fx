struct InputElement
{
	float weight;
	double value;
	uint tag;
};

struct OutputElement
{
	float weight;
	double value;
	uint tag;
};

StructuredBuffer<InputElement> input : register(t0);
RWStructuredBuffer<OutputElement> output : register(u0);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	float t0 = input[sv_dispatchthreadid.x].weight;
	output[sv_dispatchthreadid.x].weight = 2 * t0;
	uint t1 = input[sv_dispatchthreadid.x].tag;
	double t2 = input[sv_dispatchthreadid.x].value;
	output[sv_dispatchthreadid.x].value = t2 * t2;
	output[sv_dispatchthreadid.x].tag = t1 + 1;
}
