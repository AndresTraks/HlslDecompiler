min16float strength;
uint mask;
uint shift;
uint2 pair;

float4 main() : SV_Target
{
	return float4(strength, (float)(mask >> shift), (float2)pair);
}
