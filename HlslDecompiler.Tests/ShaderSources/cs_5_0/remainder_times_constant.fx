RWStructuredBuffer<uint> o : register(u0);

[numthreads(64, 1, 1)]
void main(uint sv_groupindex : SV_GroupIndex)
{
	o[sv_groupindex] = 16 * (sv_groupindex / 3) + 3 * (sv_groupindex % 3);
}
