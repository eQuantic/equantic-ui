#include <metal_stdlib>
#include <metal_math>
#include <metal_texture>
using namespace metal;

#line 90 "core"
struct vertexOutput_0
{
    float4 output_0 [[position]];
};


#line 8 "Sdf.slang"
struct DrawUniforms_0
{
    float4 inv0_0;
    float4 inv1_0;
    float4 rect_0;
    float4 radii_0;
    float4 colorA_0;
    float4 colorB_0;
    float4 gradient_0;
    float4 flags_0;
    float4 clipRect_0;
    float4 clipRadii_0;
};


#line 1084 "core"
struct KernelContext_0
{
    DrawUniforms_0 constant* u_0;
    texture2d<float, access::sample> colorTexture_0;
    texture2d<float, access::sample> coverageTexture_0;
    sampler textureSampler_0;
};


#line 498 "Sdf.slang"
[[vertex]] vertexOutput_0 fullscreen_vertex(uint vid_0 [[vertex_id]], DrawUniforms_0 constant* u_1 [[buffer(0)]], texture2d<float, access::sample> colorTexture_1 [[texture(1)]], texture2d<float, access::sample> coverageTexture_1 [[texture(0)]], sampler textureSampler_1 [[sampler(0)]])
{

#line 498
    thread KernelContext_0 kernelContext_0;

#line 498
    (&kernelContext_0)->u_0 = u_1;

#line 498
    (&kernelContext_0)->colorTexture_0 = colorTexture_1;

#line 498
    (&kernelContext_0)->coverageTexture_0 = coverageTexture_1;

#line 498
    (&kernelContext_0)->textureSampler_0 = textureSampler_1;


    array<float2, int(3)> positions_0 = { float2(-1.0f, -1.0f), float2(3.0f, -1.0f), float2(-1.0f, 3.0f) };

#line 501
    vertexOutput_0 _S1 = { float4(positions_0[vid_0], 0.0f, 1.0f) };
    return _S1;
}


#line 120
float sdRoundedRect_0(float2 p_0, float2 halfSize_0, float4 radii_1)
{

#line 120
    float r_0;


    if((p_0.x) >= 0.0f)
    {

#line 123
        if((p_0.y) >= 0.0f)
        {

#line 123
            r_0 = radii_1.z;

#line 123
        }
        else
        {

#line 123
            r_0 = radii_1.y;

#line 123
        }

#line 123
    }
    else
    {

#line 124
        if((p_0.y) >= 0.0f)
        {

#line 124
            r_0 = radii_1.w;

#line 124
        }
        else
        {

#line 124
            r_0 = radii_1.x;

#line 124
        }

#line 123
    }

    float2 q_0 = abs(p_0) - (halfSize_0 - float2(r_0) );


    return length(max(q_0, float2(0.0f) )) + min(max(q_0.x, q_0.y), 0.0f) - r_0;
}


#line 231
float cornerRadius_0(float4 radii_2, bool left_0, bool top_0)
{

#line 231
    float _S2;

    if(left_0)
    {

#line 233
        if(top_0)
        {

#line 233
            _S2 = radii_2.x;

#line 233
        }
        else
        {

#line 233
            _S2 = radii_2.w;

#line 233
        }

#line 233
    }
    else
    {

#line 233
        if(top_0)
        {

#line 233
            _S2 = radii_2.y;

#line 233
        }
        else
        {

#line 233
            _S2 = radii_2.z;

#line 233
        }

#line 233
    }

#line 233
    return _S2;
}

float sdInnerBorder_0(float2 p_1, float2 halfSize_1, float4 radii_3, float4 widths_0)
{
    float _S3 = widths_0.x;

#line 238
    float _S4 = widths_0.z;

#line 238
    float _S5 = halfSize_1.x - (_S3 + _S4) / 2.0f;

#line 238
    float _S6 = widths_0.y;

#line 238
    float _S7 = widths_0.w;

#line 238
    float _S8 = halfSize_1.y - (_S6 + _S7) / 2.0f;

#line 238
    bool _S9;
    if(_S5 <= 0.0f)
    {

#line 239
        _S9 = true;

#line 239
    }
    else
    {

#line 239
        _S9 = _S8 <= 0.0f;

#line 239
    }

#line 239
    if(_S9)
    {

#line 239
        return 3.40282306073709653e+38f;
    }
    float _S10 = p_1.x - (_S3 - _S4) / 2.0f;

#line 241
    float _S11 = p_1.y - (_S6 - _S7) / 2.0f;
    bool left_1 = _S10 < 0.0f;
    bool top_1 = _S11 < 0.0f;
    float r_1 = cornerRadius_0(radii_3, left_1, top_1);

#line 244
    float _S12;
    if(left_1)
    {

#line 245
        _S12 = _S3;

#line 245
    }
    else
    {

#line 245
        _S12 = _S4;

#line 245
    }

#line 245
    float _S13 = max(0.0f, r_1 - _S12);
    if(top_1)
    {

#line 246
        _S12 = _S6;

#line 246
    }
    else
    {

#line 246
        _S12 = _S7;

#line 246
    }

#line 246
    float _S14 = max(0.0f, r_1 - _S12);
    float _S15 = abs(_S10);

#line 247
    float qx_0 = _S15 - (_S5 - _S13);
    float _S16 = abs(_S11);

#line 248
    float qy_0 = _S16 - (_S8 - _S14);
    if(_S13 > 0.0f)
    {

#line 249
        _S9 = _S14 > 0.0f;

#line 249
    }
    else
    {

#line 249
        _S9 = false;

#line 249
    }

#line 249
    if(_S9)
    {

#line 249
        _S9 = qx_0 > 0.0f;

#line 249
    }
    else
    {

#line 249
        _S9 = false;

#line 249
    }

#line 249
    if(_S9)
    {

#line 249
        _S9 = qy_0 > 0.0f;

#line 249
    }
    else
    {

#line 249
        _S9 = false;

#line 249
    }

#line 249
    if(_S9)
    {
        float k0_0 = sqrt(qx_0 / _S13 * (qx_0 / _S13) + qy_0 / _S14 * (qy_0 / _S14));
        float _S17 = _S13 * _S13;

#line 252
        float _S18 = _S14 * _S14;
        return k0_0 * (k0_0 - 1.0f) / sqrt(qx_0 / _S17 * (qx_0 / _S17) + qy_0 / _S18 * (qy_0 / _S18));
    }

    float mx_0 = _S15 - _S5;
    float my_0 = _S16 - _S8;
    float _S19 = max(mx_0, 0.0f);

#line 258
    float _S20 = max(my_0, 0.0f);
    return sqrt(_S19 * _S19 + _S20 * _S20) + min(max(mx_0, my_0), 0.0f);
}

float nearestGap_0(float fewer_0, float more_0, float nominal_0)
{

#line 262
    bool _S21;

    if(more_0 <= 0.0f)
    {

#line 264
        _S21 = true;

#line 264
    }
    else
    {

#line 264
        _S21 = (abs(fewer_0 - nominal_0)) < (abs(more_0 - nominal_0));

#line 264
    }

#line 264
    float _S22;

#line 264
    if(_S21)
    {

#line 264
        _S22 = fewer_0;

#line 264
    }
    else
    {

#line 264
        _S22 = more_0;

#line 264
    }

#line 264
    return _S22;
}


float thinDots_0(float s_0, float length_0, float width_0, float scale_0)
{
    float period_0 = 2.0f * width_0;
    float _S23 = length_0 - width_0;

#line 271
    float left_2 = _S23 - floor(_S23 / period_0) * period_0;

#line 271
    bool _S24;
    if(left_2 < width_0)
    {

#line 272
        _S24 = true;

#line 272
    }
    else
    {

#line 272
        if(left_2 == width_0)
        {

#line 272
            _S24 = (width_0 * scale_0) >= 3.0f;

#line 272
        }
        else
        {

#line 272
            _S24 = false;

#line 272
        }

#line 272
    }

#line 272
    float shift_0;

#line 272
    if(_S24)
    {

#line 272
        shift_0 = left_2;

#line 272
    }
    else
    {

#line 272
        shift_0 = left_2 - period_0;

#line 272
    }

#line 272
    float spare_0 = shift_0 * scale_0;
    if((abs(spare_0)) <= 1.0f)
    {

#line 273
        shift_0 = trunc(spare_0);

#line 273
    }
    else
    {

#line 273
        shift_0 = floor(spare_0 / 2.0f);

#line 273
    }

#line 273
    float distance_0;
    if(spare_0 >= 3.0f)
    {

#line 274
        distance_0 = 1.0f;

#line 274
    }
    else
    {

#line 274
        distance_0 = 0.0f;

#line 274
    }

#line 274
    float end_0 = width_0 + distance_0 / scale_0;

    float _S25 = min(s_0 - end_0, length_0 - end_0 - s_0);
    float first_0 = period_0 + shift_0 / scale_0;
    float last_0 = ceil((length_0 - period_0 - first_0) / period_0) - 1.0f;
    if(last_0 >= 0.0f)
    {

        float dot_0 = first_0 + clamp(floor((s_0 - first_0 - width_0 / 2.0f) / period_0 + 0.5f), 0.0f, last_0) * period_0;

#line 282
        distance_0 = min(_S25, max(dot_0 - s_0, s_0 - dot_0 - width_0));

#line 279
    }
    else
    {

#line 279
        distance_0 = _S25;

#line 279
    }

#line 285
    return distance_0;
}


float linePattern_0(float s_1, float t_0, float length_1, float width_1, int lineKind_0, bool closed_0, float scale_1)
{
    bool dotted_0 = lineKind_0 == int(2);
    float pixels_0 = width_1 * scale_1;

#line 292
    float dash_0;
    if(dotted_0)
    {

#line 293
        dash_0 = width_1;

#line 293
    }
    else
    {

#line 293
        if(pixels_0 < 3.0f)
        {

#line 293
            dash_0 = 3.0f * width_1;

#line 293
        }
        else
        {

#line 293
            dash_0 = 2.0f * width_1;

#line 293
        }

#line 293
    }

#line 293
    float gap_0;
    if(dotted_0)
    {

#line 294
        gap_0 = width_1;

#line 294
    }
    else
    {

#line 294
        if(pixels_0 < 3.0f)
        {

#line 294
            gap_0 = 2.0f * width_1;

#line 294
        }
        else
        {

#line 294
            gap_0 = width_1;

#line 294
        }

#line 294
    }
    float _S26 = dash_0 + gap_0;

#line 295
    if(!(_S26 > 0.0f))
    {

#line 295
        return 1.0f;
    }

#line 295
    bool square_0;
    if(dotted_0)
    {

#line 296
        square_0 = pixels_0 <= 3.0f;

#line 296
    }
    else
    {

#line 296
        square_0 = false;

#line 296
    }

    if(closed_0)
    {
        float fewest_0 = floor(length_1 / _S26);
        if(fewest_0 < 1.0f)
        {

#line 301
            return 1.0f;
        }

#line 302
        float _S27 = fewest_0 + 1.0f;

#line 302
        gap_0 = nearestGap_0((length_1 - fewest_0 * dash_0) / fewest_0, (length_1 - _S27 * dash_0) / _S27, gap_0);

#line 298
    }
    else
    {



        float _S28 = 2.0f * dash_0;

#line 304
        if(length_1 <= _S28)
        {
            return 1.0f;
        }
        else
        {

#line 308
            float _S29 = _S28 + gap_0;

#line 308
            if(length_1 <= _S29)
            {
                float squeeze_0 = length_1 / _S29;

                float gap_1 = gap_0 * squeeze_0;

#line 312
                dash_0 = dash_0 * squeeze_0;

#line 312
                gap_0 = gap_1;

#line 308
            }
            else
            {



                if(!square_0)
                {
                    float fewest_1 = floor((length_1 + gap_0) / _S26);

#line 316
                    gap_0 = nearestGap_0((length_1 - fewest_1 * dash_0) / (fewest_1 - 1.0f), (length_1 - (fewest_1 + 1.0f) * dash_0) / fewest_1, gap_0);

#line 314
                }

#line 308
            }

#line 304
        }

#line 298
    }

#line 320
    float period_1 = dash_0 + gap_0;

#line 320
    bool _S30;

    if(square_0)
    {

#line 322
        _S30 = !closed_0;

#line 322
    }
    else
    {

#line 322
        _S30 = false;

#line 322
    }

#line 322
    if(_S30)
    {

#line 322
        _S30 = length_1 > (3.0f * width_1);

#line 322
    }
    else
    {

#line 322
        _S30 = false;

#line 322
    }

#line 322
    float distance_1;

#line 322
    if(_S30)
    {

#line 322
        distance_1 = thinDots_0(s_1, length_1, width_1, scale_1);

#line 322
    }
    else
    {

        if(dotted_0)
        {

#line 326
            square_0 = !square_0;

#line 326
        }
        else
        {

#line 326
            square_0 = false;

#line 326
        }

#line 326
        if(square_0)
        {
            if(closed_0)
            {

#line 328
                distance_1 = 0.0f;

#line 328
            }
            else
            {

#line 328
                distance_1 = dash_0 / 2.0f;

#line 328
            }
            float nearest_0 = floor((s_1 - distance_1) / period_1 + 0.5f);

#line 329
            float nearest_1;
            if(!closed_0)
            {

#line 330
                nearest_1 = clamp(nearest_0, 0.0f, floor((length_1 - dash_0) / period_1 + 0.5f));

#line 330
            }
            else
            {

#line 330
                nearest_1 = nearest_0;

#line 330
            }
            float along_0 = s_1 - (nearest_1 * period_1 + distance_1);

#line 331
            distance_1 = sqrt(along_0 * along_0 + t_0 * t_0) - width_1 / 2.0f;

#line 326
        }
        else
        {

#line 334
            bool _S31 = !closed_0;

#line 334
            if(_S31)
            {

#line 334
                square_0 = s_1 <= dash_0;

#line 334
            }
            else
            {

#line 334
                square_0 = false;

#line 334
            }

#line 334
            if(square_0)
            {

#line 334
                distance_1 = s_1 - dash_0;

#line 334
            }
            else
            {

                if(_S31)
                {

#line 338
                    square_0 = s_1 >= (length_1 - dash_0);

#line 338
                }
                else
                {

#line 338
                    square_0 = false;

#line 338
                }

#line 338
                if(square_0)
                {

#line 338
                    distance_1 = length_1 - dash_0 - s_1;

#line 338
                }
                else
                {



                    float phase_0 = s_1 - floor(s_1 / period_1) * period_1;
                    if(phase_0 <= dash_0)
                    {

#line 345
                        dash_0 = - min(phase_0, dash_0 - phase_0);

#line 345
                    }
                    else
                    {

#line 345
                        dash_0 = min(phase_0 - dash_0, period_1 - phase_0);

#line 345
                    }

#line 345
                    distance_1 = dash_0;

#line 338
                }

#line 334
            }

#line 326
        }

#line 322
    }

#line 347
    return clamp(0.5f - distance_1 * scale_1, 0.0f, 1.0f);
}


#line 408
float closedLine_0(float2 p_2, float2 halfSize_2, float4 radii_4, float width_2, int lineKind_1, float scale_2)
{
    float hw_0 = halfSize_2.x - width_2 / 2.0f;
    float hh_0 = halfSize_2.y - width_2 / 2.0f;
    float _S32 = max(0.0f, radii_4.x - width_2 / 2.0f);
    float _S33 = max(0.0f, radii_4.y - width_2 / 2.0f);
    float _S34 = max(0.0f, radii_4.z - width_2 / 2.0f);
    float _S35 = max(0.0f, radii_4.w - width_2 / 2.0f);

    float _S36 = 2.0f * hw_0;

#line 417
    float _S37 = max(0.0f, _S36 - _S32 - _S33);
    float _S38 = 2.0f * hh_0;

#line 418
    float _S39 = max(0.0f, _S38 - _S33 - _S34);
    float _S40 = max(0.0f, _S36 - _S34 - _S35);
    float _S41 = max(0.0f, _S38 - _S35 - _S32);
    float rightStart_0 = _S37 + 1.57079625129699707f * _S33;
    float _S42 = rightStart_0 + _S39;

#line 422
    float bottomStart_0 = _S42 + 1.57079625129699707f * _S34;
    float _S43 = bottomStart_0 + _S40;

#line 423
    float leftStart_0 = _S43 + 1.57079625129699707f * _S35;
    float length_2 = leftStart_0 + _S41 + 1.57079625129699707f * _S32;

    float _S44 = p_2.x;

#line 426
    bool left_3 = _S44 < 0.0f;
    float _S45 = p_2.y;

#line 427
    bool top_2 = _S45 < 0.0f;

#line 427
    float r_2;
    if(left_3)
    {

#line 428
        if(top_2)
        {

#line 428
            r_2 = _S32;

#line 428
        }
        else
        {

#line 428
            r_2 = _S35;

#line 428
        }

#line 428
    }
    else
    {

#line 428
        if(top_2)
        {

#line 428
            r_2 = _S33;

#line 428
        }
        else
        {

#line 428
            r_2 = _S34;

#line 428
        }

#line 428
    }
    float _S46 = abs(_S44);

#line 429
    float qx_1 = _S46 - (hw_0 - r_2);
    float _S47 = abs(_S45);

#line 430
    float qy_1 = _S47 - (hh_0 - r_2);

#line 430
    bool _S48;



    if(r_2 > 0.0f)
    {

#line 434
        _S48 = qx_1 > 0.0f;

#line 434
    }
    else
    {

#line 434
        _S48 = false;

#line 434
    }

#line 434
    if(_S48)
    {

#line 434
        _S48 = qy_1 > 0.0f;

#line 434
    }
    else
    {

#line 434
        _S48 = false;

#line 434
    }

#line 434
    float s_2;

#line 434
    float t_1;

#line 434
    if(_S48)
    {
        float phi_0 = atan2(qx_1, qy_1);
        float _S49 = sqrt(qx_1 * qx_1 + qy_1 * qy_1) - r_2;
        if(top_2)
        {

#line 438
            if(left_3)
            {

#line 438
                r_2 = length_2 - r_2 * phi_0;

#line 438
            }
            else
            {

#line 438
                r_2 = _S37 + r_2 * phi_0;

#line 438
            }

#line 438
        }
        else
        {

#line 439
            if(left_3)
            {

#line 439
                r_2 = _S43 + r_2 * phi_0;

#line 439
            }
            else
            {

#line 439
                r_2 = _S42 + r_2 * (1.57079625129699707f - phi_0);

#line 439
            }

#line 438
        }

#line 438
        s_2 = r_2;

#line 438
        t_1 = _S49;

#line 434
    }
    else
    {

#line 441
        float _S50 = _S47 - hh_0;

#line 441
        float _S51 = _S46 - hw_0;

#line 441
        if(_S50 >= _S51)
        {

            if(top_2)
            {

#line 444
                r_2 = clamp(_S44 + hw_0 - _S32, 0.0f, _S37);

#line 444
            }
            else
            {

#line 444
                r_2 = bottomStart_0 + clamp(hw_0 - _S34 - _S44, 0.0f, _S40);

#line 444
            }

#line 444
            s_2 = r_2;

#line 444
            t_1 = _S50;

#line 441
        }
        else
        {

#line 449
            if(left_3)
            {

#line 449
                r_2 = leftStart_0 + clamp(hh_0 - _S35 - _S45, 0.0f, _S41);

#line 449
            }
            else
            {

#line 449
                r_2 = rightStart_0 + clamp(_S45 + hh_0 - _S33, 0.0f, _S39);

#line 449
            }

#line 449
            s_2 = r_2;

#line 449
            t_1 = _S51;

#line 441
        }

#line 434
    }

#line 451
    return linePattern_0(s_2, t_1, length_2, width_2, lineKind_1, true, scale_2);
}


#line 351
float3 cornerArc_0(float radius_0, float width_3, float beside_0)
{
    if(radius_0 <= 0.0f)
    {

#line 353
        return float3(0.0f, 0.0f, 0.0f);
    }

#line 354
    float _S52 = max(0.0f, radius_0 - (width_3 + beside_0) / 4.0f);
    float a_0 = beside_0 * beside_0 + width_3 * width_3;
    float b_0 = -2.0f * radius_0 * (beside_0 + width_3);

    float disc_0 = b_0 * b_0 - 4.0f * a_0 * (2.0f * radius_0 * radius_0 - _S52 * _S52);

#line 358
    bool _S53;

    if(a_0 <= 0.0f)
    {

#line 360
        _S53 = true;

#line 360
    }
    else
    {

#line 360
        _S53 = disc_0 < 0.0f;

#line 360
    }

#line 360
    float angle_0;

#line 360
    if(_S53)
    {
        if(beside_0 < width_3)
        {

#line 362
            angle_0 = 1.57079625129699707f;

#line 362
        }
        else
        {

#line 362
            angle_0 = 0.0f;

#line 362
        }

#line 360
    }
    else
    {



        float at_0 = (- b_0 - sqrt(disc_0)) / (2.0f * a_0);

#line 366
        angle_0 = clamp(atan2(radius_0 - at_0 * beside_0, radius_0 - at_0 * width_3), 0.0f, 1.57079625129699707f);

#line 360
    }

#line 369
    return float3(_S52, angle_0, _S52 * angle_0);
}

float sideLine_0(float2 p_3, float2 halfSize_3, float4 radii_5, float4 widths_1, bool horizontal_0, int lineKind_2, float scale_3)
{
    float _S54 = p_3.x;

#line 374
    bool left_4 = _S54 < 0.0f;
    float _S55 = p_3.y;

#line 375
    bool top_3 = _S55 < 0.0f;
    float _S56 = halfSize_3.x;

#line 376
    float u_2 = _S56 - abs(_S54);
    float _S57 = halfSize_3.y;

#line 377
    float v_0 = _S57 - abs(_S55);

#line 377
    float width_4;
    if(horizontal_0)
    {

#line 378
        if(top_3)
        {

#line 378
            width_4 = widths_1.y;

#line 378
        }
        else
        {

#line 378
            width_4 = widths_1.w;

#line 378
        }

#line 378
    }
    else
    {

#line 378
        if(left_4)
        {

#line 378
            width_4 = widths_1.x;

#line 378
        }
        else
        {

#line 378
            width_4 = widths_1.z;

#line 378
        }

#line 378
    }

#line 378
    float beside_1;
    if(horizontal_0)
    {

#line 379
        if(left_4)
        {

#line 379
            beside_1 = widths_1.x;

#line 379
        }
        else
        {

#line 379
            beside_1 = widths_1.z;

#line 379
        }

#line 379
    }
    else
    {

#line 379
        if(top_3)
        {

#line 379
            beside_1 = widths_1.y;

#line 379
        }
        else
        {

#line 379
            beside_1 = widths_1.w;

#line 379
        }

#line 379
    }

#line 379
    float other_0;
    if(horizontal_0)
    {

#line 380
        if(left_4)
        {

#line 380
            other_0 = widths_1.z;

#line 380
        }
        else
        {

#line 380
            other_0 = widths_1.x;

#line 380
        }

#line 380
    }
    else
    {

#line 380
        if(top_3)
        {

#line 380
            other_0 = widths_1.w;

#line 380
        }
        else
        {

#line 380
            other_0 = widths_1.y;

#line 380
        }

#line 380
    }
    float here_0 = cornerRadius_0(radii_5, left_4, top_3);

#line 381
    float there_0;
    if(horizontal_0)
    {

#line 382
        there_0 = cornerRadius_0(radii_5, !left_4, top_3);

#line 382
    }
    else
    {

#line 382
        there_0 = cornerRadius_0(radii_5, left_4, !top_3);

#line 382
    }

#line 382
    float span_0;
    if(horizontal_0)
    {

#line 383
        span_0 = 2.0f * _S56;

#line 383
    }
    else
    {

#line 383
        span_0 = 2.0f * _S57;

#line 383
    }

#line 383
    float along_1;
    if(horizontal_0)
    {

#line 384
        along_1 = u_2;

#line 384
    }
    else
    {

#line 384
        along_1 = v_0;

#line 384
    }

#line 384
    float across_0;
    if(horizontal_0)
    {

#line 385
        across_0 = v_0;

#line 385
    }
    else
    {

#line 385
        across_0 = u_2;

#line 385
    }

    float3 near_0 = cornerArc_0(here_0, width_4, beside_1);

    float _S58 = near_0.z;

#line 389
    float length_3 = _S58 + max(0.0f, span_0 - here_0 - there_0) + cornerArc_0(there_0, width_4, other_0).z;

#line 389
    bool _S59;



    if(here_0 > 0.0f)
    {

#line 393
        _S59 = along_1 < here_0;

#line 393
    }
    else
    {

#line 393
        _S59 = false;

#line 393
    }

#line 393
    float s_3;

#line 393
    float t_2;

#line 393
    if(_S59)
    {
        float _S60 = here_0 - along_1;

#line 395
        float _S61 = here_0 - across_0;

#line 395
        float _S62 = near_0.y;
        float _S63 = near_0.x;
        float _S64 = sqrt(_S60 * _S60 + _S61 * _S61) - _S63;

#line 397
        s_3 = _S63 * (_S62 - clamp(atan2(max(_S60, 0.0f), _S61), 0.0f, _S62));

#line 397
        t_2 = _S64;

#line 393
    }
    else
    {

#line 402
        float _S65 = across_0 - width_4 / 2.0f;

#line 402
        s_3 = _S58 + (along_1 - here_0);

#line 402
        t_2 = _S65;

#line 393
    }

#line 404
    if(horizontal_0)
    {

#line 404
        _S59 = !left_4;

#line 404
    }
    else
    {

#line 404
        _S59 = !top_3;

#line 404
    }

#line 404
    if(_S59)
    {

#line 404
        s_3 = length_3 - s_3;

#line 404
    }
    return linePattern_0(clamp(s_3, 0.0f, length_3), t_2, length_3, width_4, lineKind_2, false, scale_3);
}


#line 455
float borderCoverage_0(float2 p_4, float2 halfSize_4, float4 radii_6, float4 widths_2, float4 over_0, int code_0, float scale_4)
{
    float outer_0 = clamp(0.5f - sdRoundedRect_0(p_4, halfSize_4, radii_6) * scale_4, 0.0f, 1.0f);
    if(outer_0 <= 0.0f)
    {

#line 458
        return 0.0f;
    }

#line 459
    float band_0 = outer_0 - clamp(0.5f - sdInnerBorder_0(p_4, halfSize_4, radii_6, widths_2) * scale_4, 0.0f, 1.0f);
    if(band_0 <= 0.0f)
    {

#line 460
        return 0.0f;
    }
    int painted_0 = code_0 & int(15);
    int lineKind_3 = code_0 >> 4U;
    float _S66 = p_4.x;

#line 464
    bool left_5 = _S66 < 0.0f;
    float _S67 = p_4.y;

#line 465
    bool top_4 = _S67 < 0.0f;
    float u_3 = halfSize_4.x - abs(_S66);
    float v_1 = halfSize_4.y - abs(_S67);

#line 467
    float wx_0;
    if(left_5)
    {

#line 468
        wx_0 = widths_2.x;

#line 468
    }
    else
    {

#line 468
        wx_0 = widths_2.z;

#line 468
    }

#line 468
    float wy_0;
    if(top_4)
    {

#line 469
        wy_0 = widths_2.y;

#line 469
    }
    else
    {

#line 469
        wy_0 = widths_2.w;

#line 469
    }

#line 469
    float horizontal_1;
    if(wy_0 <= 0.0f)
    {

#line 470
        horizontal_1 = 0.0f;

#line 470
    }
    else
    {

#line 470
        if(wx_0 <= 0.0f)
        {

#line 470
            wx_0 = 1.0f;

#line 470
        }
        else
        {

#line 470
            wx_0 = clamp(0.5f + (u_3 * wy_0 - v_1 * wx_0) / sqrt(wx_0 * wx_0 + wy_0 * wy_0) * scale_4, 0.0f, 1.0f);

#line 470
        }

#line 470
        horizontal_1 = wx_0;

#line 470
    }

    float vertical_0 = 1.0f - horizontal_1;

#line 472
    int horizontalSide_0;

    if(top_4)
    {

#line 474
        horizontalSide_0 = int(1);

#line 474
    }
    else
    {

#line 474
        horizontalSide_0 = int(4);

#line 474
    }

#line 474
    int verticalSide_0;
    if(left_5)
    {

#line 475
        verticalSide_0 = int(8);

#line 475
    }
    else
    {

#line 475
        verticalSide_0 = int(2);

#line 475
    }

#line 475
    bool closed_1;

    if(lineKind_3 != int(0))
    {

#line 477
        closed_1 = painted_0 == int(15);

#line 477
    }
    else
    {

#line 477
        closed_1 = false;

#line 477
    }
    if(closed_1)
    {

#line 478
        closed_1 = (widths_2.x) == (widths_2.y);

#line 478
    }
    else
    {

#line 478
        closed_1 = false;

#line 478
    }

#line 478
    if(closed_1)
    {

#line 478
        closed_1 = (widths_2.z) == (widths_2.y);

#line 478
    }
    else
    {

#line 478
        closed_1 = false;

#line 478
    }

#line 478
    if(closed_1)
    {

#line 478
        closed_1 = (widths_2.w) == (widths_2.y);

#line 478
    }
    else
    {

#line 478
        closed_1 = false;

#line 478
    }
    if(closed_1)
    {

#line 479
        if((radii_6.x) > 0.0f)
        {

#line 479
            closed_1 = true;

#line 479
        }
        else
        {

#line 479
            closed_1 = (radii_6.y) > 0.0f;

#line 479
        }

#line 479
        if(closed_1)
        {

#line 479
            closed_1 = true;

#line 479
        }
        else
        {

#line 479
            closed_1 = (radii_6.z) > 0.0f;

#line 479
        }

#line 479
        if(closed_1)
        {

#line 479
            closed_1 = true;

#line 479
        }
        else
        {

#line 479
            closed_1 = (radii_6.w) > 0.0f;

#line 479
        }

#line 479
    }
    else
    {

#line 479
        closed_1 = false;

#line 479
    }

#line 479
    float mine_0;
    if(closed_1)
    {

#line 480
        mine_0 = closedLine_0(p_4, halfSize_4, radii_6, widths_2.y, lineKind_3, scale_4);

#line 480
    }
    else
    {



        if(horizontal_1 > 0.0f)
        {

#line 486
            closed_1 = (painted_0 & horizontalSide_0) != int(0);

#line 486
        }
        else
        {

#line 486
            closed_1 = false;

#line 486
        }

#line 486
        if(closed_1)
        {

#line 487
            if(lineKind_3 == int(0))
            {

#line 487
                wx_0 = 1.0f;

#line 487
            }
            else
            {

#line 487
                wx_0 = sideLine_0(p_4, halfSize_4, radii_6, widths_2, true, lineKind_3, scale_4);

#line 487
            }

#line 487
            mine_0 = horizontal_1 * wx_0;

#line 486
        }
        else
        {

#line 486
            mine_0 = 0.0f;

#line 486
        }

        if(vertical_0 > 0.0f)
        {

#line 488
            closed_1 = (painted_0 & verticalSide_0) != int(0);

#line 488
        }
        else
        {

#line 488
            closed_1 = false;

#line 488
        }

#line 488
        if(closed_1)
        {

#line 489
            if(lineKind_3 == int(0))
            {

#line 489
                wx_0 = 1.0f;

#line 489
            }
            else
            {

#line 489
                wx_0 = sideLine_0(p_4, halfSize_4, radii_6, widths_2, false, lineKind_3, scale_4);

#line 489
            }

#line 489
            mine_0 = mine_0 + vertical_0 * wx_0;

#line 488
        }

#line 480
    }

#line 491
    if(mine_0 <= 0.0f)
    {

#line 491
        return 0.0f;
    }
    if(top_4)
    {

#line 493
        wx_0 = over_0.y;

#line 493
    }
    else
    {

#line 493
        wx_0 = over_0.w;

#line 493
    }

#line 493
    float _S68 = horizontal_1 * wx_0;

#line 493
    if(left_5)
    {

#line 493
        wx_0 = over_0.x;

#line 493
    }
    else
    {

#line 493
        wx_0 = over_0.z;

#line 493
    }
    return clamp(band_0 * mine_0 / max(1.0f - band_0 * (_S68 + vertical_0 * wx_0), 0.00009999999747379f), 0.0f, 1.0f);
}


#line 132
float erfApprox_0(float x_0)
{
    float a_1 = abs(x_0);
    float d_0 = 1.0f + a_1 * (0.27839300036430359f + a_1 * (0.23038899898529053f + a_1 * (0.00097200000891462f + a_1 * 0.07810799777507782f)));
    float d_1 = d_0 * d_0;

    float r_3 = 1.0f - 1.0f / (d_1 * d_1);

#line 138
    float _S69;
    if(x_0 < 0.0f)
    {

#line 139
        _S69 = - r_3;

#line 139
    }
    else
    {

#line 139
        _S69 = r_3;

#line 139
    }

#line 139
    return _S69;
}

float cornerInset_0(float radius_1, float depth_0)
{

#line 142
    bool _S70;

    if(radius_1 <= 0.0f)
    {

#line 144
        _S70 = true;

#line 144
    }
    else
    {

#line 144
        _S70 = depth_0 <= 0.0f;

#line 144
    }

#line 144
    if(_S70)
    {

#line 144
        return 0.0f;
    }

#line 145
    float _S71 = min(depth_0, radius_1);
    return radius_1 - sqrt(max(0.0f, radius_1 * radius_1 - _S71 * _S71));
}



float shadowCoverage_0(float2 p_5, float2 halfSize_5, float4 radii_7, float blur_0, float deviceScale_0)
{
    float _S72 = halfSize_5.x;

#line 153
    bool _S73;

#line 153
    if(_S72 <= 0.0f)
    {

#line 153
        _S73 = true;

#line 153
    }
    else
    {

#line 153
        _S73 = (halfSize_5.y) <= 0.0f;

#line 153
    }

#line 153
    if(_S73)
    {

#line 153
        return 0.0f;
    }

#line 154
    if(blur_0 <= 0.0f)
    {

#line 154
        return clamp(0.5f - sdRoundedRect_0(p_5, halfSize_5, radii_7) * deviceScale_0, 0.0f, 1.0f);
    }
    float sigma_0 = max(blur_0 * deviceScale_0 / 2.0f, 0.28867512941360474f) / deviceScale_0;
    float k_0 = 1.0f / (sigma_0 * 1.41421353816986084f);
    float _S74 = radii_7.x;

#line 158
    if(_S74 <= 0.0f)
    {

#line 158
        _S73 = (radii_7.y) <= 0.0f;

#line 158
    }
    else
    {

#line 158
        _S73 = false;

#line 158
    }

#line 158
    if(_S73)
    {

#line 158
        _S73 = (radii_7.z) <= 0.0f;

#line 158
    }
    else
    {

#line 158
        _S73 = false;

#line 158
    }

#line 158
    if(_S73)
    {

#line 158
        _S73 = (radii_7.w) <= 0.0f;

#line 158
    }
    else
    {

#line 158
        _S73 = false;

#line 158
    }

#line 158
    if(_S73)
    {
        float _S75 = p_5.x;
        float _S76 = halfSize_5.y;

#line 161
        float _S77 = p_5.y;

#line 160
        return 0.25f * (erfApprox_0((_S72 - _S75) * k_0) - erfApprox_0((- _S72 - _S75) * k_0)) * (erfApprox_0((_S76 - _S77) * k_0) - erfApprox_0((- _S76 - _S77) * k_0));
    }


    float _S78 = halfSize_5.y;

#line 164
    float _S79 = p_5.y;

#line 164
    float _S80 = 3.0f * sigma_0;

#line 164
    float _S81 = max(- _S78, _S79 - _S80);
    float _S82 = min(_S78, _S79 + _S80);
    if(_S82 <= _S81)
    {

#line 166
        return 0.0f;
    }
    float _S83 = (_S82 - _S81) / 8.0f;

#line 168
    float previous_0 = erfApprox_0((_S81 - _S79) * k_0);

#line 168
    int i_0 = int(0);

#line 168
    float sum_0 = 0.0f;


    for(;;)
    {

#line 171
        if(i_0 < int(8))
        {
        }
        else
        {

#line 171
            break;
        }
        float _S84 = float(i_0);

#line 173
        float next_0 = erfApprox_0((_S81 + _S83 * (_S84 + 1.0f) - _S79) * k_0);
        float y_0 = _S81 + _S83 * (_S84 + 0.5f);


        float _S85 = radii_7.w;

        float _S86 = radii_7.y;
        float _S87 = radii_7.z;
        float _S88 = p_5.x;

#line 181
        float sum_1 = sum_0 + (next_0 - previous_0) * (erfApprox_0((_S72 - max(cornerInset_0(_S86, _S86 - _S78 - y_0), cornerInset_0(_S87, y_0 - (_S78 - _S87))) - _S88) * k_0) - erfApprox_0((- _S72 + max(cornerInset_0(_S74, _S74 - _S78 - y_0), cornerInset_0(_S85, y_0 - (_S78 - _S85))) - _S88) * k_0));

#line 171
        int _S89 = i_0 + int(1);

#line 171
        previous_0 = next_0;

#line 171
        i_0 = _S89;

#line 171
        sum_0 = sum_1;

#line 171
    }

#line 184
    return 0.25f * sum_0;
}


#line 192
float sdAnnularSector_0(float2 p_6, float innerRadius_0, float outerRadius_0, float startAngle_0, float endAngle_0, float rounding_0)
{

    float rIn_0 = innerRadius_0 + rounding_0;
    float rOut_0 = outerRadius_0 - rounding_0;
    float mid_0 = (startAngle_0 + endAngle_0) / 2.0f;
    float half_0 = (endAngle_0 - startAngle_0) / 2.0f;

    float cosMid_0 = cos(mid_0);
    float sinMid_0 = sin(mid_0);
    float _S90 = p_6.x;

#line 202
    float _S91 = p_6.y;

#line 202
    float qx_2 = cosMid_0 * _S90 + sinMid_0 * _S91;
    float qy_2 = abs(- sinMid_0 * _S90 + cosMid_0 * _S91);
    float r_4 = sqrt(qx_2 * qx_2 + qy_2 * qy_2);

    float sinHalf_0 = sin(half_0);
    float cosHalf_0 = cos(half_0);
    float w_0 = qx_2 * sinHalf_0 - qy_2 * cosHalf_0;

#line 208
    float d_2;


    if(w_0 >= rounding_0)
    {

#line 211
        d_2 = max(max(rIn_0 - r_4, r_4 - rOut_0), rounding_0 - w_0);

#line 211
    }
    else
    {

#line 218
        float _S92 = rounding_0 * rounding_0;

#line 217
        float s_4 = clamp(qx_2 * cosHalf_0 + qy_2 * sinHalf_0, sqrt(max(rIn_0 * rIn_0 - _S92, 0.0f)), sqrt(max(rOut_0 * rOut_0 - _S92, 0.0f)));

#line 222
        float dx_0 = qx_2 - (s_4 * cosHalf_0 + rounding_0 * sinHalf_0);
        float dy_0 = qy_2 - (s_4 * sinHalf_0 - rounding_0 * cosHalf_0);

#line 223
        d_2 = sqrt(dx_0 * dx_0 + dy_0 * dy_0);

#line 211
    }

#line 226
    return d_2 - rounding_0;
}


#line 87
float stopValue_0(int index_0, int block_0, KernelContext_0 thread* kernelContext_1)
{
    int width_5 = int(kernelContext_1->u_0->colorA_0.x);
    int _S93 = index_0 % width_5;

#line 90
    int _S94 = block_0 * int(kernelContext_1->u_0->colorA_0.y);

#line 90
    int _S95 = index_0 / width_5;

#line 90
    int3 _S96 = int3(_S93, _S94 + _S95, int(0));

#line 90
    return ((kernelContext_1->colorTexture_0).read(vec<uint,2>(((_S96)).xy), uint(((_S96)).z))).x;
}


#line 87
float stopValue_1(int index_1, int block_1, KernelContext_0 thread* kernelContext_2)
{
    int width_6 = int(kernelContext_2->u_0->colorA_0.x);
    int _S97 = index_1 % width_6;

#line 90
    int _S98 = block_1 * int(kernelContext_2->u_0->colorA_0.y);

#line 90
    int _S99 = index_1 / width_6;

#line 90
    int3 _S100 = int3(_S97, _S98 + _S99, int(0));

#line 90
    return ((kernelContext_2->colorTexture_0).read(vec<uint,2>(((_S100)).xy), uint(((_S100)).z))).x;
}

float4 stopColor_0(int index_2, KernelContext_0 thread* kernelContext_3)
{

#line 93
    float _S101 = stopValue_1(index_2, int(1), kernelContext_3);

#line 93
    float _S102 = stopValue_1(index_2, int(2), kernelContext_3);

#line 93
    float _S103 = stopValue_1(index_2, int(3), kernelContext_3);

#line 93
    float _S104 = stopValue_1(index_2, int(4), kernelContext_3);

    return float4(_S101, _S102, _S103, _S104);
}


#line 77
float4 gradientColor_0(float4 from_0, float4 to_0, float t_3, float premultiplied_0)
{
    if(premultiplied_0 < 0.5f)
    {

#line 79
        return mix(from_0, to_0, float4(t_3) );
    }

#line 80
    float _S105 = from_0.w;

#line 80
    float _S106 = to_0.w;

#line 80
    float4 mixed_0 = mix(float4(from_0.xyz * float3(_S105) , _S105), float4(to_0.xyz * float3(_S106) , _S106), float4(t_3) );
    float _S107 = mixed_0.w;

#line 81
    float4 _S108;

#line 81
    if(_S107 > 0.0f)
    {

#line 81
        _S108 = float4(mixed_0.xyz / float3(_S107) , _S107);

#line 81
    }
    else
    {

#line 81
        _S108 = float4(0.0f, 0.0f, 0.0f, 0.0f);

#line 81
    }

#line 81
    return _S108;
}


#line 100
float4 tableColor_0(float t_4, KernelContext_0 thread* kernelContext_4)
{
    int count_0 = int(kernelContext_4->u_0->colorA_0.z);
    if(t_4 != t_4)
    {

#line 103
        float4 _S109 = stopColor_0(count_0 - int(1), kernelContext_4);

#line 103
        return _S109;
    }

#line 103
    int low_0 = int(0);

#line 103
    int high_0 = count_0;


    for(;;)
    {

#line 106
        if(low_0 < high_0)
        {
        }
        else
        {

#line 106
            break;
        }
        int middle_0 = (low_0 + high_0) / int(2);

#line 108
        float _S110 = stopValue_0(middle_0, int(0), kernelContext_4);
        if(_S110 <= t_4)
        {

#line 109
            low_0 = middle_0 + int(1);

#line 109
        }
        else
        {

#line 109
            high_0 = middle_0;

#line 109
        }

#line 106
    }

#line 111
    int at_1 = low_0 - int(1);
    if(at_1 < int(0))
    {

#line 112
        float4 _S111 = stopColor_0(int(0), kernelContext_4);

#line 112
        return _S111;
    }

#line 113
    int _S112 = count_0 - int(1);

#line 113
    if(at_1 == _S112)
    {

#line 113
        float4 _S113 = stopColor_0(_S112, kernelContext_4);

#line 113
        return _S113;
    }

#line 113
    float _S114 = stopValue_0(at_1, int(0), kernelContext_4);

    int _S115 = at_1 + int(1);

#line 115
    float _S116 = stopValue_0(_S115, int(0), kernelContext_4);

#line 115
    float4 _S117 = stopColor_0(at_1, kernelContext_4);

#line 115
    float4 _S118 = stopColor_0(_S115, kernelContext_4);
    return gradientColor_0(_S117, _S118, clamp((t_4 - _S114) / (_S116 - _S114), 0.0f, 1.0f), kernelContext_4->u_0->flags_0.w);
}


#line 116
struct pixelOutput_0
{
    float4 output_1 [[color(0)]];
};


#line 506
[[fragment]] pixelOutput_0 sdf_fragment(float4 position_0 [[position]], DrawUniforms_0 constant* u_4 [[buffer(0)]], texture2d<float, access::sample> colorTexture_2 [[texture(1)]], texture2d<float, access::sample> coverageTexture_2 [[texture(0)]], sampler textureSampler_2 [[sampler(0)]])
{

#line 506
    thread KernelContext_0 kernelContext_5;

#line 506
    (&kernelContext_5)->u_0 = u_4;

#line 506
    (&kernelContext_5)->colorTexture_0 = colorTexture_2;

#line 506
    (&kernelContext_5)->coverageTexture_0 = coverageTexture_2;

#line 506
    (&kernelContext_5)->textureSampler_0 = textureSampler_2;


    float2 pixel_0 = position_0.xy;

    float _S119 = pixel_0.x;

#line 511
    float _S120 = pixel_0.y;

#line 511
    float _S121 = _S119 * u_4->inv0_0.x + _S120 * u_4->inv0_0.y + u_4->inv0_0.z;
    float _S122 = _S119 * u_4->inv1_0.x + _S120 * u_4->inv1_0.y + u_4->inv1_0.z;

#line 510
    float2 local_0 = float2(_S121, _S122);

#line 510
    float coverage_0;

#line 510
    float dx_1;

#line 518
    if((u_4->flags_0.x) > 4.5f)
    {

#line 518
        coverage_0 = borderCoverage_0(local_0 - (&kernelContext_5)->u_0->rect_0.xy, (&kernelContext_5)->u_0->rect_0.zw, (&kernelContext_5)->u_0->radii_0, (&kernelContext_5)->u_0->gradient_0, (&kernelContext_5)->u_0->colorB_0, int(u_4->inv1_0.w), u_4->inv0_0.w);

#line 518
    }
    else
    {

#line 518
        bool _S123;



        if((u_4->flags_0.x) > 1.5f)
        {

#line 522
            if((u_4->flags_0.x) < 2.5f)
            {

#line 522
                _S123 = true;

#line 522
            }
            else
            {

#line 522
                _S123 = (u_4->flags_0.x) > 3.5f;

#line 522
            }

#line 522
        }
        else
        {

#line 522
            _S123 = false;

#line 522
        }

#line 522
        if(_S123)
        {

            float inside_0 = clamp(0.5f - sdRoundedRect_0(local_0 - (&kernelContext_5)->u_0->colorB_0.xy, (&kernelContext_5)->u_0->colorB_0.zw, (&kernelContext_5)->u_0->gradient_0) * u_4->inv0_0.w, 0.0f, 1.0f);
            bool inner_0 = (u_4->flags_0.x) > 3.5f;

            if(inner_0)
            {

#line 528
                coverage_0 = inside_0;

#line 528
            }
            else
            {

#line 528
                if(inside_0 >= 1.0f)
                {

#line 528
                    coverage_0 = 0.0f;

#line 528
                }
                else
                {

#line 528
                    coverage_0 = (1.0f - inside_0) / (1.0f - inside_0 * u_4->flags_0.w);

#line 528
                }

#line 528
            }
            if(coverage_0 <= 0.0f)
            {

#line 529
                discard_fragment();

#line 529
            }
            float shadow_0 = shadowCoverage_0(local_0 - (&kernelContext_5)->u_0->rect_0.xy, (&kernelContext_5)->u_0->rect_0.zw, (&kernelContext_5)->u_0->radii_0, u_4->inv1_0.w, u_4->inv0_0.w);
            if(inner_0)
            {

#line 531
                dx_1 = 1.0f - shadow_0;

#line 531
            }
            else
            {

#line 531
                dx_1 = shadow_0;

#line 531
            }

#line 531
            coverage_0 = dx_1 * coverage_0;

#line 522
        }
        else
        {

#line 536
            if((u_4->flags_0.x) > 2.5f)
            {

#line 536
                coverage_0 = sdAnnularSector_0(local_0 - (&kernelContext_5)->u_0->rect_0.xy, (&kernelContext_5)->u_0->radii_0.x, (&kernelContext_5)->u_0->rect_0.z, (&kernelContext_5)->u_0->radii_0.y, (&kernelContext_5)->u_0->radii_0.z, (&kernelContext_5)->u_0->radii_0.w);

#line 536
            }
            else
            {



                float d_3 = sdRoundedRect_0(local_0 - (&kernelContext_5)->u_0->rect_0.xy, (&kernelContext_5)->u_0->rect_0.zw, (&kernelContext_5)->u_0->radii_0);
                if((u_4->flags_0.x) > 0.5f)
                {

#line 543
                    _S123 = (u_4->flags_0.x) < 1.5f;

#line 543
                }
                else
                {

#line 543
                    _S123 = false;

#line 543
                }

#line 543
                if(_S123)
                {

#line 543
                    coverage_0 = abs(d_3) - u_4->inv1_0.w / 2.0f;

#line 543
                }
                else
                {

#line 543
                    coverage_0 = d_3;

#line 543
                }

#line 536
            }

#line 536
            coverage_0 = clamp(0.5f - coverage_0 * u_4->inv0_0.w, 0.0f, 1.0f);

#line 522
        }

#line 518
    }

#line 548
    if(coverage_0 <= 0.0f)
    {

#line 548
        discard_fragment();

#line 548
    }



    if((u_4->flags_0.z) > 0.5f)
    {

        float coverage_1 = coverage_0 * clamp(0.5f - sdRoundedRect_0(pixel_0 - (&kernelContext_5)->u_0->clipRect_0.xy, (&kernelContext_5)->u_0->clipRect_0.zw, (&kernelContext_5)->u_0->clipRadii_0), 0.0f, 1.0f);
        if(coverage_1 <= 0.0f)
        {

#line 556
            discard_fragment();

#line 556
        }

#line 556
        coverage_0 = coverage_1;

#line 552
    }

#line 562
    float4 _S124 = (&kernelContext_5)->u_0->colorA_0;

#line 562
    float dy_1;

#line 562
    float4 srgb_0;
    if((u_4->flags_0.y) > 3.5f)
    {
        if(((&kernelContext_5)->u_0->gradient_0.z) <= 0.0f)
        {

#line 565
            dx_1 = 0.0f;

#line 565
        }
        else
        {

#line 565
            dx_1 = (_S121 - (&kernelContext_5)->u_0->gradient_0.x) / (&kernelContext_5)->u_0->gradient_0.z;

#line 565
        }
        if(((&kernelContext_5)->u_0->gradient_0.w) <= 0.0f)
        {

#line 566
            dy_1 = 0.0f;

#line 566
        }
        else
        {

#line 566
            dy_1 = (_S122 - (&kernelContext_5)->u_0->gradient_0.y) / (&kernelContext_5)->u_0->gradient_0.w;

#line 566
        }

#line 566
        float4 _S125 = tableColor_0(sqrt(dx_1 * dx_1 + dy_1 * dy_1), &kernelContext_5);

#line 566
        srgb_0 = _S125;

#line 563
    }
    else
    {



        if((u_4->flags_0.y) > 2.5f)
        {
            float2 axis_0 = (&kernelContext_5)->u_0->gradient_0.zw - (&kernelContext_5)->u_0->gradient_0.xy;
            float len2_0 = dot(axis_0, axis_0);
            if(len2_0 <= 0.0f)
            {

#line 573
                dx_1 = 0.0f;

#line 573
            }
            else
            {

#line 573
                dx_1 = dot(local_0 - (&kernelContext_5)->u_0->gradient_0.xy, axis_0) / len2_0;

#line 573
            }

#line 573
            float4 _S126 = tableColor_0(dx_1, &kernelContext_5);

#line 573
            srgb_0 = _S126;

#line 569
        }
        else
        {



            if((u_4->flags_0.y) > 1.5f)
            {

                if(((&kernelContext_5)->u_0->gradient_0.z) <= 0.0f)
                {

#line 578
                    dx_1 = 0.0f;

#line 578
                }
                else
                {

#line 578
                    dx_1 = (_S121 - (&kernelContext_5)->u_0->gradient_0.x) / (&kernelContext_5)->u_0->gradient_0.z;

#line 578
                }
                if(((&kernelContext_5)->u_0->gradient_0.w) <= 0.0f)
                {

#line 579
                    dy_1 = 0.0f;

#line 579
                }
                else
                {

#line 579
                    dy_1 = (_S122 - (&kernelContext_5)->u_0->gradient_0.y) / (&kernelContext_5)->u_0->gradient_0.w;

#line 579
                }

#line 579
                srgb_0 = gradientColor_0((&kernelContext_5)->u_0->colorA_0, (&kernelContext_5)->u_0->colorB_0, clamp(sqrt(dx_1 * dx_1 + dy_1 * dy_1), 0.0f, 1.0f), u_4->flags_0.w);

#line 575
            }
            else
            {

#line 583
                if((u_4->flags_0.y) > 0.5f)
                {
                    float2 axis_1 = (&kernelContext_5)->u_0->gradient_0.zw - (&kernelContext_5)->u_0->gradient_0.xy;
                    float len2_1 = dot(axis_1, axis_1);
                    if(len2_1 <= 0.0f)
                    {

#line 587
                        dx_1 = 0.0f;

#line 587
                    }
                    else
                    {

#line 587
                        dx_1 = clamp(dot(local_0 - (&kernelContext_5)->u_0->gradient_0.xy, axis_1) / len2_1, 0.0f, 1.0f);

#line 587
                    }

#line 587
                    srgb_0 = gradientColor_0((&kernelContext_5)->u_0->colorA_0, (&kernelContext_5)->u_0->colorB_0, dx_1, u_4->flags_0.w);

#line 583
                }
                else
                {

#line 583
                    srgb_0 = _S124;

#line 583
                }

#line 575
            }

#line 569
        }

#line 563
    }

#line 593
    float a_2 = srgb_0.w * coverage_0;

#line 593
    pixelOutput_0 _S127 = { float4(srgb_0.xyz * float3(a_2) , a_2) };
    return _S127;
}


#line 53
float srgbToLinear_0(float c_0)
{
    float _S128 = clamp(c_0, 0.0f, 1.0f);

#line 55
    float _S129;
    if(_S128 <= 0.04044999927282333f)
    {

#line 56
        _S129 = _S128 / 12.92000007629394531f;

#line 56
    }
    else
    {

#line 56
        _S129 = pow((_S128 + 0.05499999970197678f) / 1.0549999475479126f, 2.40000009536743164f);

#line 56
    }

#line 56
    return _S129;
}


#line 41
float linearToSrgb_0(float c_1)
{
    float _S130 = clamp(c_1, 0.0f, 1.0f);

#line 43
    float _S131;
    if(_S130 <= 0.00313080009073019f)
    {

#line 44
        _S131 = _S130 * 12.92000007629394531f;

#line 44
    }
    else
    {

#line 44
        _S131 = 1.0549999475479126f * pow(_S130, 0.4166666567325592f) - 0.05499999970197678f;

#line 44
    }

#line 44
    return _S131;
}


#line 64
float glyphCoverage_0(float coverage_2, float3 srgb_1)
{
    float src_0 = linearToSrgb_0(srgbToLinear_0(srgb_1.x) * 0.2125999927520752f + srgbToLinear_0(srgb_1.y) * 0.71520000696182251f + srgbToLinear_0(srgb_1.z) * 0.07220000028610229f);

    float dst_0 = 1.0f - src_0;
    float _S132 = src_0 - dst_0;

#line 69
    if((abs(_S132)) < 0.00390625f)
    {

#line 69
        return coverage_2;
    }
    return clamp((linearToSrgb_0(srgbToLinear_0(src_0) * coverage_2 + srgbToLinear_0(dst_0) * (1.0f - coverage_2)) - dst_0) / _S132, 0.0f, 1.0f);
}


#line 71
struct pixelOutput_1
{
    float4 output_2 [[color(0)]];
};


#line 601
[[fragment]] pixelOutput_1 textured_fragment(float4 position_1 [[position]], DrawUniforms_0 constant* u_5 [[buffer(0)]], texture2d<float, access::sample> colorTexture_3 [[texture(1)]], texture2d<float, access::sample> coverageTexture_3 [[texture(0)]], sampler textureSampler_3 [[sampler(0)]])
{

#line 601
    thread KernelContext_0 kernelContext_6;

#line 601
    (&kernelContext_6)->u_0 = u_5;

#line 601
    (&kernelContext_6)->colorTexture_0 = colorTexture_3;

#line 601
    (&kernelContext_6)->coverageTexture_0 = coverageTexture_3;

#line 601
    (&kernelContext_6)->textureSampler_0 = textureSampler_3;

    float2 pixel_1 = position_1.xy;

    float _S133 = pixel_1.x;

#line 605
    float _S134 = pixel_1.y;

#line 605
    float _S135 = _S133 * u_5->inv0_0.x + _S134 * u_5->inv0_0.y + u_5->inv0_0.z;
    float _S136 = _S133 * u_5->inv1_0.x + _S134 * u_5->inv1_0.y + u_5->inv1_0.z;

#line 604
    float2 local_1 = float2(_S135, _S136);

#line 610
    float2 uv_0 = (local_1 - (u_5->rect_0.xy - u_5->rect_0.zw)) / (u_5->rect_0.zw * float2(2.0f) );
    float _S137 = uv_0.x;

#line 611
    bool _S138;

#line 611
    if(_S137 < 0.0f)
    {

#line 611
        _S138 = true;

#line 611
    }
    else
    {

#line 611
        _S138 = _S137 >= 1.0f;

#line 611
    }

#line 611
    if(_S138)
    {

#line 611
        _S138 = true;

#line 611
    }
    else
    {

#line 611
        _S138 = (uv_0.y) < 0.0f;

#line 611
    }

#line 611
    if(_S138)
    {

#line 611
        _S138 = true;

#line 611
    }
    else
    {

#line 611
        _S138 = (uv_0.y) >= 1.0f;

#line 611
    }

#line 611
    if(_S138)
    {

#line 611
        discard_fragment();

#line 611
    }



    int3 _S139 = int3(min(int((&kernelContext_6)->u_0->gradient_0.x) - int(1), int(_S137 * (&kernelContext_6)->u_0->gradient_0.x)), min(int((&kernelContext_6)->u_0->gradient_0.y) - int(1), int(uv_0.y * (&kernelContext_6)->u_0->gradient_0.y)), int(0));

#line 615
    float coverage_3 = (((&kernelContext_6)->coverageTexture_0).read(vec<uint,2>(((_S139)).xy), uint(((_S139)).z)).x);
    if(coverage_3 <= 0.0f)
    {

#line 616
        discard_fragment();

#line 616
    }

#line 623
    float4 _S140 = (&kernelContext_6)->u_0->colorA_0;

#line 623
    float coverage_4;

#line 623
    float dy_2;

#line 623
    float4 srgb_2;
    if(((&kernelContext_6)->u_0->flags_0.y) > 3.5f)
    {
        if(((&kernelContext_6)->u_0->radii_0.z) <= 0.0f)
        {

#line 626
            coverage_4 = 0.0f;

#line 626
        }
        else
        {

#line 626
            coverage_4 = (_S135 - (&kernelContext_6)->u_0->radii_0.x) / (&kernelContext_6)->u_0->radii_0.z;

#line 626
        }
        if(((&kernelContext_6)->u_0->radii_0.w) <= 0.0f)
        {

#line 627
            dy_2 = 0.0f;

#line 627
        }
        else
        {

#line 627
            dy_2 = (_S136 - (&kernelContext_6)->u_0->radii_0.y) / (&kernelContext_6)->u_0->radii_0.w;

#line 627
        }

#line 627
        float4 _S141 = tableColor_0(sqrt(coverage_4 * coverage_4 + dy_2 * dy_2), &kernelContext_6);

#line 627
        srgb_2 = _S141;

#line 624
    }
    else
    {



        if(((&kernelContext_6)->u_0->flags_0.y) > 2.5f)
        {
            float2 axis_2 = (&kernelContext_6)->u_0->radii_0.zw - (&kernelContext_6)->u_0->radii_0.xy;
            float len2_2 = dot(axis_2, axis_2);
            if(len2_2 <= 0.0f)
            {

#line 634
                coverage_4 = 0.0f;

#line 634
            }
            else
            {

#line 634
                coverage_4 = dot(local_1 - (&kernelContext_6)->u_0->radii_0.xy, axis_2) / len2_2;

#line 634
            }

#line 634
            float4 _S142 = tableColor_0(coverage_4, &kernelContext_6);

#line 634
            srgb_2 = _S142;

#line 630
        }
        else
        {



            if(((&kernelContext_6)->u_0->flags_0.y) > 1.5f)
            {

                if(((&kernelContext_6)->u_0->radii_0.z) <= 0.0f)
                {

#line 639
                    coverage_4 = 0.0f;

#line 639
                }
                else
                {

#line 639
                    coverage_4 = (_S135 - (&kernelContext_6)->u_0->radii_0.x) / (&kernelContext_6)->u_0->radii_0.z;

#line 639
                }
                if(((&kernelContext_6)->u_0->radii_0.w) <= 0.0f)
                {

#line 640
                    dy_2 = 0.0f;

#line 640
                }
                else
                {

#line 640
                    dy_2 = (_S136 - (&kernelContext_6)->u_0->radii_0.y) / (&kernelContext_6)->u_0->radii_0.w;

#line 640
                }

#line 640
                srgb_2 = gradientColor_0((&kernelContext_6)->u_0->colorA_0, (&kernelContext_6)->u_0->colorB_0, clamp(sqrt(coverage_4 * coverage_4 + dy_2 * dy_2), 0.0f, 1.0f), (&kernelContext_6)->u_0->flags_0.w);

#line 636
            }
            else
            {

#line 644
                if(((&kernelContext_6)->u_0->flags_0.y) > 0.5f)
                {
                    float2 axis_3 = (&kernelContext_6)->u_0->radii_0.zw - (&kernelContext_6)->u_0->radii_0.xy;
                    float len2_3 = dot(axis_3, axis_3);
                    if(len2_3 <= 0.0f)
                    {

#line 648
                        coverage_4 = 0.0f;

#line 648
                    }
                    else
                    {

#line 648
                        coverage_4 = clamp(dot(local_1 - (&kernelContext_6)->u_0->radii_0.xy, axis_3) / len2_3, 0.0f, 1.0f);

#line 648
                    }

#line 648
                    srgb_2 = gradientColor_0((&kernelContext_6)->u_0->colorA_0, (&kernelContext_6)->u_0->colorB_0, coverage_4, (&kernelContext_6)->u_0->flags_0.w);

#line 644
                }
                else
                {

#line 644
                    srgb_2 = _S140;

#line 644
                }

#line 636
            }

#line 630
        }

#line 624
    }

#line 654
    if(((&kernelContext_6)->u_0->flags_0.x) > 0.5f)
    {

#line 654
        coverage_4 = glyphCoverage_0(coverage_3, srgb_2.xyz);

#line 654
    }
    else
    {

#line 654
        coverage_4 = coverage_3;

#line 654
    }

    if(((&kernelContext_6)->u_0->flags_0.z) > 0.5f)
    {

        float coverage_5 = coverage_4 * clamp(0.5f - sdRoundedRect_0(pixel_1 - (&kernelContext_6)->u_0->clipRect_0.xy, (&kernelContext_6)->u_0->clipRect_0.zw, (&kernelContext_6)->u_0->clipRadii_0), 0.0f, 1.0f);
        if(coverage_5 <= 0.0f)
        {

#line 660
            discard_fragment();

#line 660
        }

#line 660
        coverage_4 = coverage_5;

#line 656
    }

#line 663
    float a_3 = srgb_2.w * coverage_4;

#line 663
    pixelOutput_1 _S143 = { float4(srgb_2.xyz * float3(a_3) , a_3) };
    return _S143;
}


#line 664
struct pixelOutput_2
{
    float4 output_3 [[color(0)]];
};


#line 674
[[fragment]] pixelOutput_2 blur_down(float4 position_2 [[position]], DrawUniforms_0 constant* u_6 [[buffer(0)]], texture2d<float, access::sample> colorTexture_4 [[texture(1)]], texture2d<float, access::sample> coverageTexture_4 [[texture(0)]], sampler textureSampler_4 [[sampler(0)]])
{

#line 674
    thread KernelContext_0 kernelContext_7;

#line 674
    (&kernelContext_7)->u_0 = u_6;

#line 674
    (&kernelContext_7)->colorTexture_0 = colorTexture_4;

#line 674
    (&kernelContext_7)->coverageTexture_0 = coverageTexture_4;

#line 674
    (&kernelContext_7)->textureSampler_0 = textureSampler_4;

    float2 uv_1 = position_2.xy / (u_6->rect_0.zw * float2(2.0f) );
    float2 half_1 = u_6->gradient_0.xy;

#line 682
    float2 _S144 = float2(half_1.x, - half_1.y);

#line 682
    pixelOutput_2 _S145 = { (((colorTexture_4).sample((textureSampler_4), (uv_1))) * float4(4.0f)  + ((colorTexture_4).sample((textureSampler_4), (uv_1 - half_1))) + ((colorTexture_4).sample((textureSampler_4), (uv_1 + half_1))) + ((colorTexture_4).sample((textureSampler_4), (uv_1 + _S144))) + ((colorTexture_4).sample((textureSampler_4), (uv_1 - _S144)))) / float4(8.0f)  };

    return _S145;
}


#line 684
struct pixelOutput_3
{
    float4 output_4 [[color(0)]];
};


#line 688
[[fragment]] pixelOutput_3 blur_up(float4 position_3 [[position]], DrawUniforms_0 constant* u_7 [[buffer(0)]], texture2d<float, access::sample> colorTexture_5 [[texture(1)]], texture2d<float, access::sample> coverageTexture_5 [[texture(0)]], sampler textureSampler_5 [[sampler(0)]])
{

#line 688
    thread KernelContext_0 kernelContext_8;

#line 688
    (&kernelContext_8)->u_0 = u_7;

#line 688
    (&kernelContext_8)->colorTexture_0 = colorTexture_5;

#line 688
    (&kernelContext_8)->coverageTexture_0 = coverageTexture_5;

#line 688
    (&kernelContext_8)->textureSampler_0 = textureSampler_5;

    float2 uv_2 = position_3.xy / (u_7->rect_0.zw * float2(2.0f) );
    float2 half_2 = u_7->gradient_0.xy;

    float _S146 = half_2.x;

#line 693
    float _S147 = - _S146;
    float _S148 = half_2.y;

#line 694
    float4 _S149 = float4(2.0f) ;



    float _S150 = - _S148;

#line 698
    pixelOutput_3 _S151 = { (((colorTexture_5).sample((textureSampler_5), (uv_2 + float2(_S147 * 2.0f, 0.0f)))) + ((colorTexture_5).sample((textureSampler_5), (uv_2 + float2(_S147, _S148)))) * _S149 + ((colorTexture_5).sample((textureSampler_5), (uv_2 + float2(0.0f, _S148 * 2.0f)))) + ((colorTexture_5).sample((textureSampler_5), (uv_2 + float2(_S146, _S148)))) * _S149 + ((colorTexture_5).sample((textureSampler_5), (uv_2 + float2(_S146 * 2.0f, 0.0f)))) + ((colorTexture_5).sample((textureSampler_5), (uv_2 + float2(_S146, _S150)))) * _S149 + ((colorTexture_5).sample((textureSampler_5), (uv_2 + float2(0.0f, _S150 * 2.0f)))) + ((colorTexture_5).sample((textureSampler_5), (uv_2 + float2(_S147, _S150)))) * _S149) / float4(12.0f)  };


    return _S151;
}


#line 701
struct pixelOutput_4
{
    float4 output_5 [[color(0)]];
};


#line 711
[[fragment]] pixelOutput_4 layer_composite(float4 position_4 [[position]], DrawUniforms_0 constant* u_8 [[buffer(0)]], texture2d<float, access::sample> colorTexture_6 [[texture(1)]], texture2d<float, access::sample> coverageTexture_6 [[texture(0)]], sampler textureSampler_6 [[sampler(0)]])
{

#line 711
    thread KernelContext_0 kernelContext_9;

#line 711
    (&kernelContext_9)->u_0 = u_8;

#line 711
    (&kernelContext_9)->colorTexture_0 = colorTexture_6;

#line 711
    (&kernelContext_9)->coverageTexture_0 = coverageTexture_6;

#line 711
    (&kernelContext_9)->textureSampler_0 = textureSampler_6;

    float2 pixel_2 = position_4.xy;

    float _S152 = pixel_2.x;

#line 715
    float _S153 = pixel_2.y;



    float2 uv_3 = (float2(_S152 * u_8->inv0_0.x + _S153 * u_8->inv0_0.y + u_8->inv0_0.z, _S152 * u_8->inv1_0.x + _S153 * u_8->inv1_0.y + u_8->inv1_0.z) - (u_8->rect_0.xy - u_8->rect_0.zw)) / (u_8->rect_0.zw * float2(2.0f) );
    float _S154 = uv_3.x;

#line 720
    bool _S155;

#line 720
    if(_S154 < 0.0f)
    {

#line 720
        _S155 = true;

#line 720
    }
    else
    {

#line 720
        _S155 = _S154 >= 1.0f;

#line 720
    }

#line 720
    if(_S155)
    {

#line 720
        _S155 = true;

#line 720
    }
    else
    {

#line 720
        _S155 = (uv_3.y) < 0.0f;

#line 720
    }

#line 720
    if(_S155)
    {

#line 720
        _S155 = true;

#line 720
    }
    else
    {

#line 720
        _S155 = (uv_3.y) >= 1.0f;

#line 720
    }

#line 720
    if(_S155)
    {

#line 720
        discard_fragment();

#line 720
    }



    int3 _S156 = int3(min(int((&kernelContext_9)->u_0->gradient_0.x) - int(1), int(_S154 * (&kernelContext_9)->u_0->gradient_0.x)), min(int((&kernelContext_9)->u_0->gradient_0.y) - int(1), int(uv_3.y * (&kernelContext_9)->u_0->gradient_0.y)), int(0));

#line 724
    float4 texel_0 = (((&kernelContext_9)->colorTexture_0).read(vec<uint,2>(((_S156)).xy), uint(((_S156)).z)));

    float alpha_0 = (&kernelContext_9)->u_0->colorA_0.w;

#line 726
    float alpha_1;
    if(((&kernelContext_9)->u_0->flags_0.z) > 0.5f)
    {

#line 727
        alpha_1 = alpha_0 * clamp(0.5f - sdRoundedRect_0(pixel_2 - (&kernelContext_9)->u_0->clipRect_0.xy, (&kernelContext_9)->u_0->clipRect_0.zw, (&kernelContext_9)->u_0->clipRadii_0), 0.0f, 1.0f);

#line 727
    }
    else
    {

#line 727
        alpha_1 = alpha_0;

#line 727
    }

#line 732
    if(alpha_1 <= 0.0f)
    {

#line 732
        discard_fragment();

#line 732
    }

#line 732
    pixelOutput_4 _S157 = { texel_0 * float4(alpha_1)  };

    return _S157;
}


#line 47
float3 linearToSrgb3_0(float3 c_2)
{
    return float3(linearToSrgb_0(c_2.x), linearToSrgb_0(c_2.y), linearToSrgb_0(c_2.z));
}


#line 49
struct pixelOutput_5
{
    float4 output_6 [[color(0)]];
};


#line 743
[[fragment]] pixelOutput_5 textured_rgba_fragment(float4 position_5 [[position]], DrawUniforms_0 constant* u_9 [[buffer(0)]], texture2d<float, access::sample> colorTexture_7 [[texture(1)]], texture2d<float, access::sample> coverageTexture_7 [[texture(0)]], sampler textureSampler_7 [[sampler(0)]])
{

#line 743
    thread KernelContext_0 kernelContext_10;

#line 743
    (&kernelContext_10)->u_0 = u_9;

#line 743
    (&kernelContext_10)->colorTexture_0 = colorTexture_7;

#line 743
    (&kernelContext_10)->coverageTexture_0 = coverageTexture_7;

#line 743
    (&kernelContext_10)->textureSampler_0 = textureSampler_7;

    float2 pixel_3 = position_5.xy;

    float _S158 = pixel_3.x;

#line 747
    float _S159 = pixel_3.y;



    float2 uv_4 = (float2(_S158 * u_9->inv0_0.x + _S159 * u_9->inv0_0.y + u_9->inv0_0.z, _S158 * u_9->inv1_0.x + _S159 * u_9->inv1_0.y + u_9->inv1_0.z) - (u_9->rect_0.xy - u_9->rect_0.zw)) / (u_9->rect_0.zw * float2(2.0f) );
    float _S160 = uv_4.x;

#line 752
    bool _S161;

#line 752
    if(_S160 < 0.0f)
    {

#line 752
        _S161 = true;

#line 752
    }
    else
    {

#line 752
        _S161 = _S160 >= 1.0f;

#line 752
    }

#line 752
    if(_S161)
    {

#line 752
        _S161 = true;

#line 752
    }
    else
    {

#line 752
        _S161 = (uv_4.y) < 0.0f;

#line 752
    }

#line 752
    if(_S161)
    {

#line 752
        _S161 = true;

#line 752
    }
    else
    {

#line 752
        _S161 = (uv_4.y) >= 1.0f;

#line 752
    }

#line 752
    if(_S161)
    {

#line 752
        discard_fragment();

#line 752
    }



    int3 _S162 = int3(min(int((&kernelContext_10)->u_0->gradient_0.x) - int(1), int(_S160 * (&kernelContext_10)->u_0->gradient_0.x)), min(int((&kernelContext_10)->u_0->gradient_0.y) - int(1), int(uv_4.y * (&kernelContext_10)->u_0->gradient_0.y)), int(0));

#line 756
    float4 texel_1 = (((&kernelContext_10)->colorTexture_0).read(vec<uint,2>(((_S162)).xy), uint(((_S162)).z)));

#line 756
    float coverage_6;

    if(((&kernelContext_10)->u_0->flags_0.y) > 0.5f)
    {

#line 758
        coverage_6 = 1.0f;

#line 758
    }
    else
    {

#line 758
        coverage_6 = (&kernelContext_10)->u_0->colorA_0.w;

#line 758
    }
    if(((&kernelContext_10)->u_0->flags_0.z) > 0.5f)
    {

#line 759
        coverage_6 = coverage_6 * clamp(0.5f - sdRoundedRect_0(pixel_3 - (&kernelContext_10)->u_0->clipRect_0.xy, (&kernelContext_10)->u_0->clipRect_0.zw, (&kernelContext_10)->u_0->clipRadii_0), 0.0f, 1.0f);

#line 759
    }

#line 765
    float a_4 = texel_1.w * coverage_6;
    if(a_4 <= 0.0f)
    {

#line 766
        discard_fragment();

#line 766
    }

#line 766
    pixelOutput_5 _S163 = { float4(linearToSrgb3_0(texel_1.xyz) * float3(a_4) , a_4) };
    return _S163;
}


#line 774
float tileTexel_0(float offset_0, float period_2, float extent_0, float repeats_0, float size_0)
{

#line 774
    bool _S164;

    if(!(period_2 > 0.0f))
    {

#line 776
        _S164 = true;

#line 776
    }
    else
    {

#line 776
        _S164 = !(extent_0 > 0.0f);

#line 776
    }

#line 776
    if(_S164)
    {

#line 776
        _S164 = true;

#line 776
    }
    else
    {

#line 776
        _S164 = size_0 <= 0.0f;

#line 776
    }

#line 776
    if(_S164)
    {

#line 776
        return -1.0f;
    }

#line 777
    float cell_0 = floor(offset_0 / period_2);
    float within_0 = offset_0 - cell_0 * period_2;

#line 778
    float cell_1;

#line 778
    float within_1;


    if(within_0 < 0.0f)
    {

#line 781
        float within_2 = within_0 + period_2;

#line 781
        cell_1 = cell_0 - 1.0f;

#line 781
        within_1 = within_2;

#line 781
    }
    else
    {

#line 782
        if(within_0 >= period_2)
        {

#line 782
            float within_3 = within_0 - period_2;

#line 782
            cell_1 = cell_0 + 1.0f;

#line 782
            within_1 = within_3;

#line 782
        }
        else
        {

#line 782
            cell_1 = cell_0;

#line 782
            within_1 = within_0;

#line 782
        }

#line 781
    }

    if(repeats_0 < 0.5f)
    {

#line 783
        _S164 = cell_1 != 0.0f;

#line 783
    }
    else
    {

#line 783
        _S164 = false;

#line 783
    }

#line 783
    if(_S164)
    {

#line 783
        return -1.0f;
    }

#line 784
    if(within_1 >= extent_0)
    {

#line 784
        _S164 = extent_0 < period_2;

#line 784
    }
    else
    {

#line 784
        _S164 = false;

#line 784
    }

#line 784
    if(_S164)
    {

#line 784
        return -1.0f;
    }

#line 785
    return min(within_1 / extent_0, 1.0f) * size_0;
}


#line 794
int tileIndex_0(int index_3, int size_1, float wraps_0)
{
    if(wraps_0 < 0.5f)
    {

#line 796
        return clamp(index_3, int(0), size_1 - int(1));
    }

#line 796
    int _S165;
    if(index_3 < int(0))
    {

#line 797
        int _S166 = size_1 - int(1);

#line 797
        int _S167 = (int(-1) - index_3) % size_1;

#line 797
        _S165 = _S166 - _S167;

#line 797
    }
    else
    {

#line 797
        int _S168 = index_3 % size_1;

#line 797
        _S165 = _S168;

#line 797
    }

#line 797
    return _S165;
}


float4 tileTexelPremultiplied_0(int x_1, int y_1, KernelContext_0 thread* kernelContext_11)
{
    int3 _S169 = int3(x_1, y_1, int(0));

#line 803
    float4 texel_2 = ((kernelContext_11->colorTexture_0).read(vec<uint,2>(((_S169)).xy), uint(((_S169)).z)));
    float _S170 = texel_2.w;

#line 804
    return float4(texel_2.xyz * float3(_S170) , _S170);
}


#line 804
struct pixelOutput_6
{
    float4 output_7 [[color(0)]];
};


#line 816
[[fragment]] pixelOutput_6 tiled_rgba_fragment(float4 position_6 [[position]], DrawUniforms_0 constant* u_10 [[buffer(0)]], texture2d<float, access::sample> colorTexture_8 [[texture(1)]], texture2d<float, access::sample> coverageTexture_8 [[texture(0)]], sampler textureSampler_8 [[sampler(0)]])
{

#line 816
    thread KernelContext_0 kernelContext_12;

#line 816
    (&kernelContext_12)->u_0 = u_10;

#line 816
    (&kernelContext_12)->colorTexture_0 = colorTexture_8;

#line 816
    (&kernelContext_12)->coverageTexture_0 = coverageTexture_8;

#line 816
    (&kernelContext_12)->textureSampler_0 = textureSampler_8;

    float2 pixel_4 = position_6.xy;

    float _S171 = pixel_4.x;

#line 820
    float _S172 = pixel_4.y;

#line 820
    float _S173 = _S171 * u_10->inv0_0.x + _S172 * u_10->inv0_0.y + u_10->inv0_0.z;
    float _S174 = _S171 * u_10->inv1_0.x + _S172 * u_10->inv1_0.y + u_10->inv1_0.z;



    float2 inside_1 = (float2(_S173, _S174) - (u_10->rect_0.xy - u_10->rect_0.zw)) / (u_10->rect_0.zw * float2(2.0f) );
    float _S175 = inside_1.x;

#line 826
    bool _S176;

#line 826
    if(_S175 < 0.0f)
    {

#line 826
        _S176 = true;

#line 826
    }
    else
    {

#line 826
        _S176 = _S175 >= 1.0f;

#line 826
    }

#line 826
    if(_S176)
    {

#line 826
        _S176 = true;

#line 826
    }
    else
    {

#line 826
        _S176 = (inside_1.y) < 0.0f;

#line 826
    }

#line 826
    if(_S176)
    {

#line 826
        _S176 = true;

#line 826
    }
    else
    {

#line 826
        _S176 = (inside_1.y) >= 1.0f;

#line 826
    }

#line 826
    if(_S176)
    {

#line 826
        discard_fragment();

#line 826
    }

    float x_2 = tileTexel_0(_S173 - (&kernelContext_12)->u_0->radii_0.x, (&kernelContext_12)->u_0->radii_0.z, (&kernelContext_12)->u_0->colorA_0.x, (&kernelContext_12)->u_0->colorB_0.x, (&kernelContext_12)->u_0->gradient_0.x);
    if(x_2 < 0.0f)
    {

#line 829
        discard_fragment();

#line 829
    }
    float y_2 = tileTexel_0(_S174 - (&kernelContext_12)->u_0->radii_0.y, (&kernelContext_12)->u_0->radii_0.w, (&kernelContext_12)->u_0->colorA_0.y, (&kernelContext_12)->u_0->colorB_0.y, (&kernelContext_12)->u_0->gradient_0.y);
    if(y_2 < 0.0f)
    {

#line 831
        discard_fragment();

#line 831
    }

    int width_7 = int((&kernelContext_12)->u_0->gradient_0.x);
    int height_0 = int((&kernelContext_12)->u_0->gradient_0.y);
    float fx_0 = x_2 - 0.5f;
    float fy_0 = y_2 - 0.5f;
    float x0_0 = floor(fx_0);
    float y0_0 = floor(fy_0);
    float ax_0 = fx_0 - x0_0;
    float ay_0 = fy_0 - y0_0;
    int _S177 = int(x0_0);

#line 841
    int left_6 = tileIndex_0(_S177, width_7, (&kernelContext_12)->u_0->colorB_0.z);
    int right_0 = tileIndex_0(_S177 + int(1), width_7, (&kernelContext_12)->u_0->colorB_0.z);
    int _S178 = int(y0_0);

#line 843
    int top_5 = tileIndex_0(_S178, height_0, (&kernelContext_12)->u_0->colorB_0.w);
    int bottom_0 = tileIndex_0(_S178 + int(1), height_0, (&kernelContext_12)->u_0->colorB_0.w);

#line 844
    float4 _S179 = tileTexelPremultiplied_0(left_6, top_5, &kernelContext_12);

#line 844
    float4 _S180 = tileTexelPremultiplied_0(right_0, top_5, &kernelContext_12);
    float4 _S181 = float4(ax_0) ;

#line 845
    float4 above_0 = mix(_S179, _S180, _S181);

#line 845
    float4 _S182 = tileTexelPremultiplied_0(left_6, bottom_0, &kernelContext_12);

#line 845
    float4 _S183 = tileTexelPremultiplied_0(right_0, bottom_0, &kernelContext_12);

    float4 filtered_0 = mix(above_0, mix(_S182, _S183, _S181), float4(ay_0) );

    float coverage_7 = (&kernelContext_12)->u_0->colorA_0.w;

#line 849
    float coverage_8;
    if(((&kernelContext_12)->u_0->flags_0.z) > 0.5f)
    {

#line 850
        coverage_8 = coverage_7 * clamp(0.5f - sdRoundedRect_0(pixel_4 - (&kernelContext_12)->u_0->clipRect_0.xy, (&kernelContext_12)->u_0->clipRect_0.zw, (&kernelContext_12)->u_0->clipRadii_0), 0.0f, 1.0f);

#line 850
    }
    else
    {

#line 850
        coverage_8 = coverage_7;

#line 850
    }

#line 856
    float _S184 = filtered_0.w;

#line 856
    if(_S184 <= 0.0f)
    {

#line 856
        discard_fragment();

#line 856
    }

#line 856
    float3 _S185 = float3(_S184) ;


    float4 result_0 = float4(linearToSrgb3_0(filtered_0.xyz / _S185) * _S185, _S184) * float4(coverage_8) ;
    if((result_0.w) <= 0.0f)
    {

#line 860
        discard_fragment();

#line 860
    }

#line 860
    pixelOutput_6 _S186 = { result_0 };
    return _S186;
}


#line 873
float maskParameter_0(float2 local_2, KernelContext_0 thread* kernelContext_13)
{

#line 873
    float dx_2;

    if((kernelContext_13->u_0->flags_0.y) > 1.5f)
    {
        float2 offset_1 = local_2 - kernelContext_13->u_0->gradient_0.xy;

#line 877
        bool beyond_0;



        if((kernelContext_13->u_0->gradient_0.z) > 0.0f)
        {

#line 881
            float _S187 = clamp(offset_1.x / kernelContext_13->u_0->gradient_0.z, -9.9999998430674944e+17f, 9.9999998430674944e+17f);

#line 881
            beyond_0 = false;

#line 881
            dx_2 = _S187;

#line 881
        }
        else
        {

#line 881
            beyond_0 = (offset_1.x) != 0.0f;

#line 881
            dx_2 = 0.0f;

#line 881
        }

#line 881
        float dy_3;
        if((kernelContext_13->u_0->gradient_0.w) > 0.0f)
        {

#line 882
            dy_3 = clamp(offset_1.y / kernelContext_13->u_0->gradient_0.w, -9.9999998430674944e+17f, 9.9999998430674944e+17f);

#line 882
        }
        else
        {

#line 882
            if((offset_1.y) != 0.0f)
            {

#line 882
                beyond_0 = true;

#line 882
            }

#line 882
            dy_3 = 0.0f;

#line 882
        }
        if(beyond_0)
        {

#line 883
            dx_2 = 9.9999998430674944e+17f;

#line 883
        }
        else
        {

#line 883
            dx_2 = min(sqrt(dx_2 * dx_2 + dy_3 * dy_3), 9.9999998430674944e+17f);

#line 883
        }

#line 883
        return dx_2;
    }
    float2 axis_4 = kernelContext_13->u_0->gradient_0.zw - kernelContext_13->u_0->gradient_0.xy;
    float len2_4 = dot(axis_4, axis_4);
    if(len2_4 <= 0.0f)
    {

#line 887
        dx_2 = 0.0f;

#line 887
    }
    else
    {

#line 887
        dx_2 = clamp(dot(local_2 - kernelContext_13->u_0->gradient_0.xy, axis_4) / len2_4, -9.9999998430674944e+17f, 9.9999998430674944e+17f);

#line 887
    }

#line 887
    return dx_2;
}


#line 898
float maskStopOpacity_0(int index_4, KernelContext_0 thread* kernelContext_14)
{
    int width_8 = int(kernelContext_14->u_0->colorB_0.x);
    int _S188 = index_4 % width_8;

#line 901
    int _S189 = int(kernelContext_14->u_0->colorB_0.y);

#line 901
    int _S190 = index_4 / width_8;

#line 901
    int3 _S191 = int3(_S188, _S189 + _S190, int(0));

#line 901
    return ((kernelContext_14->coverageTexture_0).read(vec<uint,2>(((_S191)).xy), uint(((_S191)).z)).x);
}


#line 892
float maskStopOffset_0(int index_5, KernelContext_0 thread* kernelContext_15)
{
    int width_9 = int(kernelContext_15->u_0->colorB_0.x);
    int _S192 = index_5 % width_9;

#line 895
    int _S193 = index_5 / width_9;

#line 895
    int3 _S194 = int3(_S192, _S193, int(0));

#line 895
    return ((kernelContext_15->coverageTexture_0).read(vec<uint,2>(((_S194)).xy), uint(((_S194)).z)).x);
}


#line 909
float maskOpacity_0(float t_5, KernelContext_0 thread* kernelContext_16)
{
    int count_1 = int(kernelContext_16->u_0->flags_0.w);
    if(t_5 != t_5)
    {

#line 912
        float _S195 = maskStopOpacity_0(count_1 - int(1), kernelContext_16);

#line 912
        return _S195;
    }

#line 912
    int low_1 = int(0);

#line 912
    int high_1 = count_1;


    for(;;)
    {

#line 915
        if(low_1 < high_1)
        {
        }
        else
        {

#line 915
            break;
        }
        int middle_1 = (low_1 + high_1) / int(2);

#line 917
        float _S196 = maskStopOffset_0(middle_1, kernelContext_16);
        if(_S196 <= t_5)
        {

#line 918
            low_1 = middle_1 + int(1);

#line 918
        }
        else
        {

#line 918
            high_1 = middle_1;

#line 918
        }

#line 915
    }

#line 920
    int at_2 = low_1 - int(1);
    if(at_2 < int(0))
    {

#line 921
        float _S197 = maskStopOpacity_0(int(0), kernelContext_16);

#line 921
        return _S197;
    }

#line 922
    int _S198 = count_1 - int(1);

#line 922
    if(at_2 == _S198)
    {

#line 922
        float _S199 = maskStopOpacity_0(_S198, kernelContext_16);

#line 922
        return _S199;
    }

#line 922
    float _S200 = maskStopOffset_0(at_2, kernelContext_16);

    int _S201 = at_2 + int(1);

#line 924
    float _S202 = maskStopOffset_0(_S201, kernelContext_16);

#line 924
    float _S203 = maskStopOpacity_0(at_2, kernelContext_16);

#line 924
    float _S204 = maskStopOpacity_0(_S201, kernelContext_16);


    return _S203 + (_S204 - _S203) * saturate((t_5 - _S200) / (_S202 - _S200));
}


#line 927
struct pixelOutput_7
{
    float4 output_8 [[color(0)]];
};


#line 938
[[fragment]] pixelOutput_7 opacity_mask_composite(float4 position_7 [[position]], DrawUniforms_0 constant* u_11 [[buffer(0)]], texture2d<float, access::sample> colorTexture_9 [[texture(1)]], texture2d<float, access::sample> coverageTexture_9 [[texture(0)]], sampler textureSampler_9 [[sampler(0)]])
{

#line 938
    thread KernelContext_0 kernelContext_17;

#line 938
    (&kernelContext_17)->u_0 = u_11;

#line 938
    (&kernelContext_17)->colorTexture_0 = colorTexture_9;

#line 938
    (&kernelContext_17)->coverageTexture_0 = coverageTexture_9;

#line 938
    (&kernelContext_17)->textureSampler_0 = textureSampler_9;

    float2 pixel_5 = position_7.xy;

    float _S205 = pixel_5.x;

#line 942
    float _S206 = pixel_5.y;

#line 941
    float2 local_3 = float2(_S205 * u_11->inv0_0.x + _S206 * u_11->inv0_0.y + u_11->inv0_0.z, _S205 * u_11->inv1_0.x + _S206 * u_11->inv1_0.y + u_11->inv1_0.z);

#line 947
    float edge_0 = clamp(0.5f - sdRoundedRect_0(local_3 - u_11->rect_0.xy, u_11->rect_0.zw, float4(0.0f, 0.0f, 0.0f, 0.0f)) * u_11->inv0_0.w, 0.0f, 1.0f);
    if(edge_0 <= 0.0f)
    {

#line 948
        discard_fragment();

#line 948
    }

    int3 _S207 = int3(int2(pixel_5), int(0));

#line 950
    float4 texel_3 = (((&kernelContext_17)->colorTexture_0).read(vec<uint,2>(((_S207)).xy), uint(((_S207)).z)));
    if((texel_3.w) <= 0.0f)
    {

#line 951
        discard_fragment();

#line 951
    }

    float _S208 = (&kernelContext_17)->u_0->colorA_0.w * edge_0;

#line 953
    float _S209 = maskParameter_0(local_3, &kernelContext_17);

#line 953
    float _S210 = maskOpacity_0(_S209, &kernelContext_17);

#line 953
    float alpha_2 = _S208 * _S210;

#line 953
    float alpha_3;
    if(((&kernelContext_17)->u_0->flags_0.z) > 0.5f)
    {

#line 954
        alpha_3 = alpha_2 * clamp(0.5f - sdRoundedRect_0(pixel_5 - (&kernelContext_17)->u_0->clipRect_0.xy, (&kernelContext_17)->u_0->clipRect_0.zw, (&kernelContext_17)->u_0->clipRadii_0), 0.0f, 1.0f);

#line 954
    }
    else
    {

#line 954
        alpha_3 = alpha_2;

#line 954
    }

#line 961
    if(!(alpha_3 > 0.0f))
    {

#line 961
        discard_fragment();

#line 961
    }

#line 961
    pixelOutput_7 _S211 = { texel_3 * float4(min(alpha_3, 1.0f))  };

    return _S211;
}

