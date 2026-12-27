Texture2D<uint> mask;

float4 main(noperspective float4 sv_position : SV_Position) : SV_Target
{
	float4 o;

	int4 r0;
	r0.xy = (int2)sv_position.xy;
	r0.zw = int2(0, 0);
	r0.x = mask.Load(r0.xyz).x;
	r0.y = (uint)r0.x != 0 ? 31 - firstbithigh((uint)r0.x) : -1;
	r0.y = -(r0.y) + 31;
	r0.y = asint((float)r0.y);
	r0.y = asint(asfloat(r0.y) * 0.0322580636);
	o.y = (r0.x != 0) ? asfloat(r0.y) : -0.0322580636;
	r0.y = reversebits(r0.x);
	r0.y = (uint)r0.y >> 24;
	r0.y = asint((float)(uint)r0.y);
	o.w = asfloat(r0.y) * 0.00392156886;
	r0.y = countbits(r0.x);
	r0.x = firstbitlow(r0.x);
	r0.x = asint((float)r0.x);
	o.z = asfloat(r0.x) * 0.0322580636;
	r0.x = asint((float)(uint)r0.y);
	o.x = asfloat(r0.x) * 0.03125;

	return o;
}
