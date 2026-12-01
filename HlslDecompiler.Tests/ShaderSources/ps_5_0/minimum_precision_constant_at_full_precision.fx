min10float4 c;

float4 main(float4 v : V) : SV_Target
{
	precise float4 t0 = (float4)c + 2 + 2 + 3 + v;
	return t0;
}
