float4 main() : SV_Target
{
	float4 o;

	if (-1 != 0) discard;
	o = float4(1, 1, 1, 1);

	return o;
}
