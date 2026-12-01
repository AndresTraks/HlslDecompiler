min10float4 c;

float4 main(float4 v : V) : SV_Target
{
	precise float4 o;

	precise float4 r0;
	r0 = c + float4(2, 2, 2, 2);
	r0 = r0 + float4(2, 2, 2, 2);
	r0 = r0 + float4(3, 3, 3, 3);
	o = r0 + v;

	return o;
}
